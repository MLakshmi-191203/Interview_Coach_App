namespace InterviewCoach.Shared.DTOs;

public class InterviewSessionDto
{
    public string Id { get; set; } = string.Empty;
    public string Role { get; set; } = string.Empty;
    public string InterviewType { get; set; } = string.Empty;
    public string Difficulty { get; set; } = string.Empty;
    public List<InterviewQuestionDto> Questions { get; set; } = new();
}
