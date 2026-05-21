namespace InterviewCoach.Shared.Models;

public class UserProfile
{
    public string Id { get; set; } = string.Empty;
    public string UserId { get; set; } = string.Empty;
    public string FullName { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string TargetRole { get; set; } = string.Empty;
    public string ExperienceLevel { get; set; } = string.Empty;
    public string PreferredLanguage { get; set; } = string.Empty;
    public string ResumeStatus { get; set; } = "Not Uploaded";
}
