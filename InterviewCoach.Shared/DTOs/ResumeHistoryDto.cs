namespace InterviewCoach.Shared.DTOs;

public class ResumeHistoryDto
{
    public string Id { get; set; } = string.Empty;
    public string FileName { get; set; } = string.Empty;
    public int ResumeScore { get; set; }
    public DateTime UploadedAt { get; set; }
}
