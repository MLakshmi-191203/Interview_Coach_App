namespace InterviewCoach.Shared.Models;

public class Resume
{
    public string Id { get; set; } = Guid.NewGuid().ToString();
    public string UserId { get; set; } = string.Empty;
    public string StoredFileName { get; set; } = string.Empty;
    public string OriginalFileName { get; set; } = string.Empty;
    public string FilePath { get; set; } = string.Empty;
    public DateTime UploadedAt { get; set; } = DateTime.UtcNow;
    public string ResumeText { get; set; } = string.Empty;
    public int ResumeScore { get; set; } = 0;
}
