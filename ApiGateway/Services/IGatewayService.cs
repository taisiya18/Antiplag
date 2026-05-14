using Shared.Models;

namespace ApiGateway.Services;

public interface IGatewayService
{
    Task<Work?> UploadFileAsync(WorkSubmissionRequest request, IFormFile file);
    Task<Work?> GetWorkAsync(Guid workId);
    Task<bool> AnalyzeWorkAsync(Guid workId);
    Task<WorkReportResponse?> GetWorkReportsAsync(Guid workId);
    Task<string?> GetWordCloudAsync(Guid workId);
}

