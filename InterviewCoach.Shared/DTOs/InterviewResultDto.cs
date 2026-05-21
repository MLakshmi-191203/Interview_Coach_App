namespace InterviewCoach.Shared.DTOs;

public class InterviewResultDto
{
    public string Id { get; set; } = string.Empty;
    public string Role { get; set; } = string.Empty;
    public string InterviewType { get; set; } = string.Empty;
    public string Difficulty { get; set; } = string.Empty;
    public int YearsOfExperience { get; set; }
    public DateTime StartedAt { get; set; }
    public int OverallScore { get; set; }
    public List<InterviewQuestionResultDto> Questions { get; set; } = new();
}
