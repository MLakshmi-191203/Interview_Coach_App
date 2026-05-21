using System.ComponentModel.DataAnnotations;

namespace InterviewCoach.Shared.Models;

public class InterviewSession
{
    [Key]
    public string Id { get; set; } = Guid.NewGuid().ToString();

    [Required]
    public string UserId { get; set; } = string.Empty;

    [Required]
    public string Role { get; set; } = string.Empty;

    public int Experience { get; set; }

    [Required]
    public string InterviewType { get; set; } = string.Empty;

    [Required]
    public string Difficulty { get; set; } = string.Empty;

    public DateTime StartedAt { get; set; } = DateTime.UtcNow;

    public ICollection<InterviewQuestion> Questions { get; set; } = new List<InterviewQuestion>();
}
