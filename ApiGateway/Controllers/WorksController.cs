using Microsoft.AspNetCore.Mvc;
using ApiGateway.Services;
using Shared.Models;

namespace ApiGateway.Controllers;

[ApiController]
[Route("api/[controller]")]
public class WorksController : ControllerBase
{
    private readonly IGatewayService _gatewayService;
    private readonly ILogger<WorksController> _logger;

    public WorksController(IGatewayService gatewayService, ILogger<WorksController> logger)
    {
        _gatewayService = gatewayService;
        _logger = logger;
    }

    /// <summary>
    /// Отправить работу на проверку
    /// </summary>
    [HttpPost("submit")]
    public async Task<ActionResult<Work>> SubmitWork([FromForm] WorkSubmissionRequest request, IFormFile file)
    {
        try
        {
            if (file == null || file.Length == 0)
            {
                return BadRequest(new { error = "File is required" });
            }

            // Сохраняем файл через File Storing Service
            var work = await _gatewayService.UploadFileAsync(request, file);
            
            if (work == null)
            {
                return StatusCode(503, new { error = "File Storing Service is unavailable" });
            }

            // Запускаем анализ асинхронно
            _ = Task.Run(async () =>
            {
                try
                {
                    await _gatewayService.AnalyzeWorkAsync(work.Id);
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, $"Error analyzing work {work.Id}");
                }
            });

            return Ok(work);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error submitting work");
            return StatusCode(500, new { error = "Internal server error" });
        }
    }

    /// <summary>
    /// Получить аналитику по контрольной работе
    /// </summary>
    [HttpGet("{workId}/reports")]
    public async Task<ActionResult<WorkReportResponse>> GetWorkReports(Guid workId)
    {
        try
        {
            var reports = await _gatewayService.GetWorkReportsAsync(workId);
            
            if (reports == null)
            {
                return StatusCode(503, new { error = "File Analysis Service is unavailable" });
            }

            return Ok(reports);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting work reports");
            return StatusCode(500, new { error = "Internal server error" });
        }
    }

    /// <summary>
    /// Получить информацию о работе
    /// </summary>
    [HttpGet("{workId}")]
    public async Task<ActionResult<Work>> GetWork(Guid workId)
    {
        try
        {
            var work = await _gatewayService.GetWorkAsync(workId);
            
            if (work == null)
            {
                return NotFound();
            }

            return Ok(work);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting work");
            return StatusCode(500, new { error = "Internal server error" });
        }
    }

    /// <summary>
    /// Получить облако слов для работы
    /// </summary>
    [HttpGet("{workId}/wordcloud")]
    public async Task<ActionResult> GetWordCloud(Guid workId)
    {
        try
        {
            var wordCloudUrl = await _gatewayService.GetWordCloudAsync(workId);
            
            if (string.IsNullOrEmpty(wordCloudUrl))
            {
                return StatusCode(503, new { error = "File Analysis Service is unavailable or work not found" });
            }

            return Ok(new { wordCloudUrl });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting word cloud");
            return StatusCode(500, new { error = "Internal server error" });
        }
    }
}

