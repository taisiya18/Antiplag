using Shared.Models;

namespace FileStoringService.Services;

public interface IFileStorageService
{
    Task<Work> SaveFileAsync(WorkSubmissionRequest request, IFormFile file);
    Task<Work?> GetWorkAsync(Guid workId);
    Task<List<Work>> GetAllWorksAsync();
}

