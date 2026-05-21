using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace InterviewCoach.Shared.Models;

public class InterviewQuestion
{
    [Key]
    public string Id { get; set; } = Guid.NewGuid().ToString();

    [Required]
    public string InterviewSessionId { get; set; } = string.Empty;

    [Required]
    public string QuestionText { get; set; } = string.Empty;

    public string SuggestedAnswer { get; set; } = string.Empty;

    public string UserAnswer { get; set; } = string.Empty;

    public string Feedback { get; set; } = string.Empty;

    public int Score { get; set; }

    [JsonIgnore]
    public InterviewSession? InterviewSession { get; set; }
}
