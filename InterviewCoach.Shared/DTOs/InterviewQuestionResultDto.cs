namespace InterviewCoach.Shared.DTOs;

public class InterviewQuestionResultDto
{
    public string Id { get; set; } = string.Empty;
    public int QuestionNumber { get; set; }
    public string QuestionText { get; set; } = string.Empty;
    public string UserAnswer { get; set; } = string.Empty;
    public string SuggestedAnswer { get; set; } = string.Empty;
    public string Feedback { get; set; } = string.Empty;
    public int Score { get; set; }
}
