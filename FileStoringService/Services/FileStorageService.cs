using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Hosting;
using FileStoringService.Data;
using Shared.Models;

namespace FileStoringService.Services;

public class FileStorageService : IFileStorageService
{
    private readonly ApplicationDbContext _context;
    private readonly IWebHostEnvironment _environment;
    private readonly ILogger<FileStorageService> _logger;
    private readonly string _uploadsPath;

    public FileStorageService(
        ApplicationDbContext context,
        IWebHostEnvironment environment,
        ILogger<FileStorageService> logger)
    {
        _context = context;
        _environment = environment;
        _logger = logger;
        _uploadsPath = Path.Combine(_environment.ContentRootPath, "uploads");
        
        if (!Directory.Exists(_uploadsPath))
        {
            Directory.CreateDirectory(_uploadsPath);
        }
    }

    public async Task<Work> SaveFileAsync(WorkSubmissionRequest request, IFormFile file)
    {
        var work = new Work
        {
            Id = Guid.NewGuid(),
            StudentName = request.StudentName,
            AssignmentId = request.AssignmentId,
            SubmittedAt = DateTime.UtcNow,
            FileName = file.FileName
        };

        var fileExtension = Path.GetExtension(file.FileName);
        var fileName = $"{work.Id}{fileExtension}";
        work.FilePath = Path.Combine(_uploadsPath, fileName);

        using (var stream = new FileStream(work.FilePath, FileMode.Create))
        {
            await file.CopyToAsync(stream);
        }

        _context.Works.Add(work);
        await _context.SaveChangesAsync();

        _logger.LogInformation($"File saved: {work.FilePath} for work {work.Id}");
        return work;
    }

    public async Task<Work?> GetWorkAsync(Guid workId)
    {
        return await _context.Works.FindAsync(workId);
    }

    public async Task<List<Work>> GetAllWorksAsync()
    {
        return await _context.Works.ToListAsync();
    }
}

