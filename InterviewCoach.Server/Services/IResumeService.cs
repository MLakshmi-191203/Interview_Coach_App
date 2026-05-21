using Microsoft.AspNetCore.Http;
using InterviewCoach.Shared.DTOs;

namespace InterviewCoach.Server.Services;

public interface IResumeService
{
    Task<ResumeUploadResponseDto> UploadAndParseAsync(IFormFile file, string userId);
    Task<IEnumerable<ResumeHistoryDto>> GetRecentResumesAsync(string userId);
    Task<bool> DeleteResumeAsync(string id, string userId);
    Task<(byte[] content, string contentType, string fileName)?> DownloadResumeAsync(string id, string userId);
}
