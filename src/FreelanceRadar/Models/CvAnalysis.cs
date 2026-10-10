namespace FreelanceRadar.Models;

public class CvAnalysis : IAuditable
{
    public int Id { get; set; }

    public int CvFileId { get; set; }
    public CvFile CvFile { get; set; } = null!;

    public CvAnalysisStatus Status { get; set; } = CvAnalysisStatus.Pending;
    public string? ExtractedDataJson { get; set; }
    public string? ErrorMessage { get; set; }

    public DateTime? CompletedAt { get; set; }
    public DateTime? ConfirmedAt { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
}