namespace InterviewCoach.Shared.DTOs;

public class ResumeUploadResponseDto
{
    public string ResumeId { get; set; } = string.Empty;
    public string Message { get; set; } = string.Empty;
    public bool IsSuccess { get; set; }
}
