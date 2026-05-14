using Microsoft.AspNetCore.Mvc;
using FileAnalysisService.Services;
using Shared.Models;

namespace FileAnalysisService.Controllers;

[ApiController]
[Route("api/[controller]")]
public class AnalysisController : ControllerBase
{
    private readonly IAnalysisService _analysisService;
    private readonly ILogger<AnalysisController> _logger;

    public AnalysisController(IAnalysisService analysisService, ILogger<AnalysisController> logger)
    {
        _analysisService = analysisService;
        _logger = logger;
    }

    /// <summary>
    /// Запустить анализ работы
    /// </summary>
    [HttpPost("analyze/{workId}")]
    public async Task<ActionResult<AnalysisReport>> AnalyzeWork(Guid workId)
    {
        try
        {
            var report = await _analysisService.AnalyzeWorkAsync(workId);
            return Ok(report);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error analyzing work");
            return StatusCode(500, new { error = "Internal server error" });
        }
    }

    /// <summary>
    /// Получить отчет по работе
    /// </summary>
    [HttpGet("reports/{reportId}")]
    public async Task<ActionResult<AnalysisReport>> GetReport(Guid reportId)
    {
        try
        {
            var report = await _analysisService.GetReportAsync(reportId);
            if (report == null)
            {
                return NotFound();
            }
            return Ok(report);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting report");
            return StatusCode(500, new { error = "Internal server error" });
        }
    }

    /// <summary>
    /// Получить все отчеты по работе
    /// </summary>
    [HttpGet("works/{workId}/reports")]
    public async Task<ActionResult<WorkReportResponse>> GetWorkReports(Guid workId)
    {
        try
        {
            var response = await _analysisService.GetWorkReportsAsync(workId);
            return Ok(response);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting work reports");
            return StatusCode(500, new { error = "Internal server error" });
        }
    }

    /// <summary>
    /// Получить облако слов для работы
    /// </summary>
    [HttpGet("works/{workId}/wordcloud")]
    public async Task<ActionResult<string>> GetWordCloud(Guid workId)
    {
        try
        {
            var wordCloudUrl = await _analysisService.GenerateWordCloudAsync(workId);
            if (string.IsNullOrEmpty(wordCloudUrl))
            {
                return NotFound("Work not found or cannot generate word cloud");
            }
            return Ok(new { wordCloudUrl });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error generating word cloud");
            return StatusCode(500, new { error = "Internal server error" });
        }
    }
}

