using System.ComponentModel.DataAnnotations;

namespace InterviewCoach.Shared.DTOs;

public class InterviewSetupDto
{
    [Required(ErrorMessage = "Target Role is required.")]
    public string Role { get; set; } = string.Empty;

    [Required(ErrorMessage = "Job Description is required.")]
    public string JobDescription { get; set; } = string.Empty;

    [Required(ErrorMessage = "Experience is required.")]
    [Range(0, 50, ErrorMessage = "Experience must be between 0 and 50 years.")]
    public int YearsOfExperience { get; set; }

    [Required(ErrorMessage = "Interview Type is required.")]
    public string InterviewType { get; set; } = "Technical";

    [Required(ErrorMessage = "Difficulty Level is required.")]
    public string Difficulty { get; set; } = "Medium";
}
