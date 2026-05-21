namespace InterviewCoach.Shared.DTOs;

public class ResumeAnalysisDto
{
    public int Score { get; set; }
    public List<string> Strengths { get; set; } = new();
    public List<string> Weaknesses { get; set; } = new();
    public List<string> ExtractedSkills { get; set; } = new();
}
