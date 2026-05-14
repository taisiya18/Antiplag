using Microsoft.Extensions.Options;
using Shared.Models;
using System.Text.Json;

namespace ApiGateway.Services;

public class GatewayService : IGatewayService
{
    private readonly IHttpClientFactory _httpClientFactory;
    private readonly ServiceOptions _serviceOptions;
    private readonly ILogger<GatewayService> _logger;

    public GatewayService(
        IHttpClientFactory httpClientFactory,
        IOptions<ServiceOptions> serviceOptions,
        ILogger<GatewayService> logger)
    {
        _httpClientFactory = httpClientFactory;
        _serviceOptions = serviceOptions.Value;
        _logger = logger;
    }

    public async Task<Work?> UploadFileAsync(WorkSubmissionRequest request, IFormFile file)
    {
        try
        {
            var httpClient = _httpClientFactory.CreateClient();
            httpClient.Timeout = TimeSpan.FromMinutes(5);

            using var content = new MultipartFormDataContent();
            content.Add(new StringContent(request.StudentName), "StudentName");
            content.Add(new StringContent(request.AssignmentId), "AssignmentId");
            content.Add(new StreamContent(file.OpenReadStream()), "file", file.FileName);

            var response = await httpClient.PostAsync($"{_serviceOptions.FileStoringService}/api/Files/upload", content);
            
            if (response.IsSuccessStatusCode)
            {
                var json = await response.Content.ReadAsStringAsync();
                return JsonSerializer.Deserialize<Work>(json, new JsonSerializerOptions { PropertyNameCaseInsensitive = true });
            }
            
            _logger.LogWarning($"File Storing Service returned {response.StatusCode}");
            return null;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error uploading file to File Storing Service");
            return null;
        }
    }

    public async Task<Work?> GetWorkAsync(Guid workId)
    {
        try
        {
            var httpClient = _httpClientFactory.CreateClient();
            var response = await httpClient.GetAsync($"{_serviceOptions.FileStoringService}/api/Files/{workId}");
            
            if (response.IsSuccessStatusCode)
            {
                var json = await response.Content.ReadAsStringAsync();
                return JsonSerializer.Deserialize<Work>(json, new JsonSerializerOptions { PropertyNameCaseInsensitive = true });
            }
            
            return null;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, $"Error getting work {workId} from File Storing Service");
            return null;
        }
    }

    public async Task<bool> AnalyzeWorkAsync(Guid workId)
    {
        try
        {
            var httpClient = _httpClientFactory.CreateClient();
            httpClient.Timeout = TimeSpan.FromMinutes(10); // Анализ может занять время
            
            var response = await httpClient.PostAsync($"{_serviceOptions.FileAnalysisService}/api/Analysis/analyze/{workId}", null);
            
            return response.IsSuccessStatusCode;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, $"Error analyzing work {workId} in File Analysis Service");
            return false;
        }
    }

    public async Task<WorkReportResponse?> GetWorkReportsAsync(Guid workId)
    {
        try
        {
            var httpClient = _httpClientFactory.CreateClient();
            var response = await httpClient.GetAsync($"{_serviceOptions.FileAnalysisService}/api/Analysis/works/{workId}/reports");
            
            if (response.IsSuccessStatusCode)
            {
                var json = await response.Content.ReadAsStringAsync();
                return JsonSerializer.Deserialize<WorkReportResponse>(json, new JsonSerializerOptions { PropertyNameCaseInsensitive = true });
            }
            
            return null;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, $"Error getting reports for work {workId} from File Analysis Service");
            return null;
        }
    }

    public async Task<string?> GetWordCloudAsync(Guid workId)
    {
        try
        {
            var httpClient = _httpClientFactory.CreateClient();
            var response = await httpClient.GetAsync($"{_serviceOptions.FileAnalysisService}/api/Analysis/works/{workId}/wordcloud");
            
            if (response.IsSuccessStatusCode)
            {
                var json = await response.Content.ReadAsStringAsync();
                var result = JsonSerializer.Deserialize<JsonElement>(json);
                
                if (result.TryGetProperty("wordCloudUrl", out var urlElement))
                {
                    return urlElement.GetString();
                }
            }
            
            return null;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, $"Error getting word cloud for work {workId} from File Analysis Service");
            return null;
        }
    }
}

public class ServiceOptions
{
    public string FileStoringService { get; set; } = "http://filestoringservice:80";
    public string FileAnalysisService { get; set; } = "http://fileanalysisservice:80";
}

