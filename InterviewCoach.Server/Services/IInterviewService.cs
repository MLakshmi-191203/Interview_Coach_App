using InterviewCoach.Shared.DTOs;

namespace InterviewCoach.Server.Services;

public interface IInterviewService
{
    Task<InterviewSessionDto> StartInterviewAsync(InterviewSetupDto setup, string userId);
    Task<bool> SubmitAnswersAsync(string sessionId, List<InterviewAnswerDto> answers, string userId);
    Task<InterviewSessionDto?> GetSessionAsync(string sessionId, string userId);
    Task<InterviewResultDto?> GetSessionResultAsync(string sessionId, string userId);
}
