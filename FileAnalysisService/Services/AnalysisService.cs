using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Microsoft.AspNetCore.Hosting;
using FileAnalysisService.Data;
using Shared.Models;
using System.Text;
using System.Text.Json;

namespace FileAnalysisService.Services;

public class AnalysisService : IAnalysisService
{
    private readonly ApplicationDbContext _context;
    private readonly IWebHostEnvironment _environment;
    private readonly ILogger<AnalysisService> _logger;
    private readonly IHttpClientFactory _httpClientFactory;
    private readonly FileStoringServiceOptions _fileStoringOptions;
    private readonly string _reportsPath;

    public AnalysisService(
        ApplicationDbContext context,
        IWebHostEnvironment environment,
        ILogger<AnalysisService> logger,
        IHttpClientFactory httpClientFactory,
        IOptions<FileStoringServiceOptions> fileStoringOptions)
    {
        _context = context;
        _environment = environment;
        _logger = logger;
        _httpClientFactory = httpClientFactory;
        _fileStoringOptions = fileStoringOptions.Value;
        _reportsPath = Path.Combine(_environment.ContentRootPath, "reports");
        
        if (!Directory.Exists(_reportsPath))
        {
            Directory.CreateDirectory(_reportsPath);
        }
    }

    public async Task<AnalysisReport> AnalyzeWorkAsync(Guid workId)
    {
        // Получаем информацию о работе из File Storing Service
        var work = await GetWorkFromStorageServiceAsync(workId);
        if (work == null)
        {
            throw new Exception($"Work {workId} not found");
        }

        // Скачиваем файл
        var fileContent = await DownloadFileFromStorageServiceAsync(workId);
        if (fileContent == null)
        {
            throw new Exception($"Cannot download file for work {workId}");
        }

        // Проверяем на плагиат
        var plagiarismCheck = await CheckPlagiarismAsync(workId, fileContent, work.AssignmentId);

        // Создаем отчет
        var report = new AnalysisReport
        {
            Id = Guid.NewGuid(),
            WorkId = workId,
            Status = "Completed",
            HasPlagiarism = plagiarismCheck.HasPlagiarism,
            SimilarWorkId = plagiarismCheck.SimilarWorkId,
            SimilarityScore = plagiarismCheck.SimilarityScore,
            CreatedAt = DateTime.UtcNow
        };

        // Сохраняем отчет в файл
        var reportJson = JsonSerializer.Serialize(report, new JsonSerializerOptions { WriteIndented = true });
        report.ReportPath = Path.Combine(_reportsPath, $"{report.Id}.json");
        await System.IO.File.WriteAllTextAsync(report.ReportPath, reportJson);

        _context.Reports.Add(report);
        await _context.SaveChangesAsync();

        _logger.LogInformation($"Analysis completed for work {workId}, plagiarism: {plagiarismCheck.HasPlagiarism}");
        return report;
    }

    public async Task<AnalysisReport?> GetReportAsync(Guid reportId)
    {
        return await _context.Reports.FindAsync(reportId);
    }

    public async Task<WorkReportResponse> GetWorkReportsAsync(Guid workId)
    {
        var reports = await _context.Reports
            .Where(r => r.WorkId == workId)
            .OrderByDescending(r => r.CreatedAt)
            .ToListAsync();

        var response = new WorkReportResponse
        {
            WorkId = workId,
            Reports = reports.Select(r => new ReportInfo
            {
                ReportId = r.Id,
                Status = r.Status,
                HasPlagiarism = r.HasPlagiarism,
                CreatedAt = r.CreatedAt
            }).ToList()
        };

        return response;
    }

    public async Task<string?> GenerateWordCloudAsync(Guid workId)
    {
        // Получаем информацию о работе
        var work = await GetWorkFromStorageServiceAsync(workId);
        if (work == null)
        {
            return null;
        }

        // Скачиваем файл
        var fileContent = await DownloadFileFromStorageServiceAsync(workId);
        if (fileContent == null)
        {
            return null;
        }

        // Извлекаем текст из файла (упрощенная версия - для текстовых файлов)
        var text = ExtractTextFromFile(fileContent);
        if (string.IsNullOrWhiteSpace(text))
        {
            return null;
        }

        // Генерируем облако слов через QuickChart API
        var wordCloudUrl = GenerateWordCloudUrl(text);
        return wordCloudUrl;
    }

    private async Task<Work?> GetWorkFromStorageServiceAsync(Guid workId)
    {
        try
        {
            var httpClient = _httpClientFactory.CreateClient();
            var response = await httpClient.GetAsync($"{_fileStoringOptions.BaseUrl}/api/Files/{workId}");
            
            if (response.IsSuccessStatusCode)
            {
                var json = await response.Content.ReadAsStringAsync();
                return JsonSerializer.Deserialize<Work>(json, new JsonSerializerOptions { PropertyNameCaseInsensitive = true });
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, $"Error getting work {workId} from storage service");
        }
        
        return null;
    }

    private async Task<byte[]?> DownloadFileFromStorageServiceAsync(Guid workId)
    {
        try
        {
            var httpClient = _httpClientFactory.CreateClient();
            var response = await httpClient.GetAsync($"{_fileStoringOptions.BaseUrl}/api/Files/{workId}/download");
            
            if (response.IsSuccessStatusCode)
            {
                return await response.Content.ReadAsByteArrayAsync();
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, $"Error downloading file for work {workId}");
        }
        
        return null;
    }

    private async Task<(bool HasPlagiarism, Guid? SimilarWorkId, double? SimilarityScore)> CheckPlagiarismAsync(
        Guid currentWorkId, byte[] fileContent, string assignmentId)
    {
        // Получаем все работы по тому же заданию
        var allWorks = await GetAllWorksForAssignmentAsync(assignmentId);
        
        // Ищем работы, сданные раньше текущей
        var currentWork = await GetWorkFromStorageServiceAsync(currentWorkId);
        if (currentWork == null)
        {
            return (false, null, null);
        }

        var earlierWorks = allWorks
            .Where(w => w.Id != currentWorkId && w.SubmittedAt < currentWork.SubmittedAt)
            .ToList();

        if (earlierWorks.Count == 0)
        {
            return (false, null, null);
        }

        // Сравниваем содержимое файлов
        var currentText = ExtractTextFromFile(fileContent);
        
        foreach (var earlierWork in earlierWorks)
        {
            var earlierFileContent = await DownloadFileFromStorageServiceAsync(earlierWork.Id);
            if (earlierFileContent == null) continue;

            var earlierText = ExtractTextFromFile(earlierFileContent);
            var similarity = CalculateSimilarity(currentText, earlierText);
            
            // Если схожесть больше 80%, считаем это плагиатом
            if (similarity > 0.8)
            {
                _logger.LogWarning($"Plagiarism detected: work {currentWorkId} is similar to work {earlierWork.Id} ({similarity:P})");
                return (true, earlierWork.Id, similarity);
            }
        }

        return (false, null, null);
    }

    private async Task<List<Work>> GetAllWorksForAssignmentAsync(string assignmentId)
    {
        try
        {
            var httpClient = _httpClientFactory.CreateClient();
            var response = await httpClient.GetAsync($"{_fileStoringOptions.BaseUrl}/api/Files");
            
            if (response.IsSuccessStatusCode)
            {
                var json = await response.Content.ReadAsStringAsync();
                var allWorks = JsonSerializer.Deserialize<List<Work>>(json, new JsonSerializerOptions { PropertyNameCaseInsensitive = true });
                return allWorks?.Where(w => w.AssignmentId == assignmentId).ToList() ?? new List<Work>();
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, $"Error getting works for assignment {assignmentId}");
        }
        
        return new List<Work>();
    }

    private string ExtractTextFromFile(byte[] fileContent)
    {
        // Упрощенная версия - пытаемся прочитать как текст
        try
        {
            // Пробуем UTF-8
            return Encoding.UTF8.GetString(fileContent);
        }
        catch
        {
            try
            {
                // Пробуем другие кодировки
                return Encoding.GetEncoding("windows-1251").GetString(fileContent);
            }
            catch
            {
                return string.Empty;
            }
        }
    }

    private double CalculateSimilarity(string text1, string text2)
    {
        if (string.IsNullOrWhiteSpace(text1) || string.IsNullOrWhiteSpace(text2))
        {
            return 0;
        }

        // Упрощенный алгоритм схожести на основе общих слов
        var words1 = text1.ToLowerInvariant()
            .Split(new[] { ' ', '\n', '\r', '\t', '.', ',', '!', '?', ';', ':' }, StringSplitOptions.RemoveEmptyEntries)
            .Where(w => w.Length > 3)
            .ToHashSet();

        var words2 = text2.ToLowerInvariant()
            .Split(new[] { ' ', '\n', '\r', '\t', '.', ',', '!', '?', ';', ':' }, StringSplitOptions.RemoveEmptyEntries)
            .Where(w => w.Length > 3)
            .ToHashSet();

        if (words1.Count == 0 || words2.Count == 0)
        {
            return 0;
        }

        var intersection = words1.Intersect(words2).Count();
        var union = words1.Union(words2).Count();

        return union > 0 ? (double)intersection / union : 0;
    }

    private string GenerateWordCloudUrl(string text)
    {
        // Извлекаем слова и считаем частоту
        var words = text.ToLowerInvariant()
            .Split(new[] { ' ', '\n', '\r', '\t', '.', ',', '!', '?', ';', ':' }, StringSplitOptions.RemoveEmptyEntries)
            .Where(w => w.Length > 3)
            .GroupBy(w => w)
            .OrderByDescending(g => g.Count())
            .Take(50)
            .Select(g => new { word = g.Key, count = g.Count() })
            .ToList();

        // Формируем данные для QuickChart
        var wordData = words.Select(w => $"{w.word}:{w.count}").ToArray();
        var dataString = string.Join(",", wordData);

        // Формируем URL для QuickChart Word Cloud API
        var encodedData = Uri.EscapeDataString(dataString);
        var url = $"https://quickchart.io/wordcloud?text={encodedData}&width=800&height=400";
        
        return url;
    }
}

public class FileStoringServiceOptions
{
    public string BaseUrl { get; set; } = "http://filestoringservice:80";
}

