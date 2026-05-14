using Shared.Models;

namespace FileAnalysisService.Services;

public interface IAnalysisService
{
    Task<AnalysisReport> AnalyzeWorkAsync(Guid workId);
    Task<AnalysisReport?> GetReportAsync(Guid reportId);
    Task<WorkReportResponse> GetWorkReportsAsync(Guid workId);
    Task<string?> GenerateWordCloudAsync(Guid workId);
}

