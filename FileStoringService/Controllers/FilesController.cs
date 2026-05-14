using Microsoft.AspNetCore.Mvc;
using FileStoringService.Services;
using Shared.Models;

namespace FileStoringService.Controllers;

[ApiController]
[Route("api/[controller]")]
public class FilesController : ControllerBase
{
    private readonly IFileStorageService _fileStorageService;
    private readonly ILogger<FilesController> _logger;

    public FilesController(IFileStorageService fileStorageService, ILogger<FilesController> logger)
    {
        _fileStorageService = fileStorageService;
        _logger = logger;
    }

    /// <summary>
    /// Загрузить файл работы
    /// </summary>
    [HttpPost("upload")]
    public async Task<ActionResult<Work>> UploadFile([FromForm] WorkSubmissionRequest request, IFormFile file)
    {
        try
        {
            if (file == null || file.Length == 0)
            {
                return BadRequest("File is required");
            }

            var work = await _fileStorageService.SaveFileAsync(request, file);
            return Ok(work);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error uploading file");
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
            var work = await _fileStorageService.GetWorkAsync(workId);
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
    /// Получить все работы
    /// </summary>
    [HttpGet]
    public async Task<ActionResult<List<Work>>> GetAllWorks()
    {
        try
        {
            var works = await _fileStorageService.GetAllWorksAsync();
            return Ok(works);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error getting all works");
            return StatusCode(500, new { error = "Internal server error" });
        }
    }

    /// <summary>
    /// Скачать файл работы
    /// </summary>
    [HttpGet("{workId}/download")]
    public async Task<IActionResult> DownloadFile(Guid workId)
    {
        try
        {
            var work = await _fileStorageService.GetWorkAsync(workId);
            if (work == null)
            {
                return NotFound();
            }

            if (!System.IO.File.Exists(work.FilePath))
            {
                return NotFound("File not found on disk");
            }

            var fileBytes = await System.IO.File.ReadAllBytesAsync(work.FilePath);
            return File(fileBytes, "application/octet-stream", work.FileName);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error downloading file");
            return StatusCode(500, new { error = "Internal server error" });
        }
    }
}
