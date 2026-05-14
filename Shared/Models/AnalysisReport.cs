namespace Shared.Models;

public class AnalysisReport
{
    public Guid Id { get; set; }
    public Guid WorkId { get; set; }
    public string Status { get; set; } = "Pending";
    public bool HasPlagiarism { get; set; }
    public string ReportPath { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
    public Guid? SimilarWorkId { get; set; }
    public double? SimilarityScore { get; set; }
}

