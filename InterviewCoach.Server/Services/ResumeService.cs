using System.Text;
using DocumentFormat.OpenXml.Packaging;
using DocumentFormat.OpenXml.Wordprocessing;
using InterviewCoach.Server.Data;
using InterviewCoach.Shared.DTOs;
using InterviewCoach.Shared.Models;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using UglyToad.PdfPig;

namespace InterviewCoach.Server.Services;

public class ResumeService : IResumeService
{
    private readonly ApplicationDbContext _context;
    private readonly IWebHostEnvironment _environment;
    private readonly string _uploadFolder;

    public ResumeService(ApplicationDbContext context, IWebHostEnvironment environment)
    {
        _context = context;
        _environment = environment;
        _uploadFolder = Path.Combine(_environment.WebRootPath, "uploads", "resumes");
    }

    public async Task<ResumeUploadResponseDto> UploadAndParseAsync(IFormFile file, string userId)
    {
        if (file == null || file.Length == 0)
        {
            return new ResumeUploadResponseDto { IsSuccess = false, Message = "File is empty" };
        }

        if (file.Length > 10 * 1024 * 1024)
        {
            return new ResumeUploadResponseDto { IsSuccess = false, Message = "File size exceeds 10MB limit" };
        }

        var extension = Path.GetExtension(file.FileName).ToLowerInvariant();
        if (extension != ".pdf" && extension != ".docx")
        {
            return new ResumeUploadResponseDto { IsSuccess = false, Message = "Invalid file type. Only PDF and DOCX are allowed." };
        }

        // Ensure directory exists
        if (!Directory.Exists(_uploadFolder))
        {
            Directory.CreateDirectory(_uploadFolder);
        }

        var uniqueFileName = $"{Guid.NewGuid()}{extension}";
        var filePath = Path.Combine(_uploadFolder, uniqueFileName);

        try
        {
            // Save file
            using (var stream = new FileStream(filePath, FileMode.Create))
            {
                await file.CopyToAsync(stream);
            }
        }
        catch (Exception ex)
        {
            return new ResumeUploadResponseDto { IsSuccess = false, Message = $"Failed to save upload file: {ex.Message}" };
        }

        string extractedText = string.Empty;
        try
        {
            extractedText = ParseFile(filePath, extension);
        }
        catch (Exception ex)
        {
            // Clean up file if parsing fails
            if (File.Exists(filePath))
            {
                File.Delete(filePath);
            }
            return new ResumeUploadResponseDto { IsSuccess = false, Message = $"Failed to parse resume: {ex.Message}" };
        }

        try
        {
            var resume = new Resume
            {
                UserId = userId,
                StoredFileName = uniqueFileName,
                OriginalFileName = file.FileName,
                FilePath = Path.Combine("uploads", "resumes", uniqueFileName),
                ResumeText = extractedText,
                UploadedAt = DateTime.UtcNow,
                ResumeScore = CalculateBasicScore(extractedText) // Add a mock or simple score logic
            };

            _context.Resumes.Add(resume);
            
            // Also update the UserProfile ResumeStatus
            var profile = _context.UserProfiles.FirstOrDefault(p => p.UserId == userId);
            if (profile != null)
            {
                profile.ResumeStatus = "Uploaded";
            }

            await _context.SaveChangesAsync();

            return new ResumeUploadResponseDto
            {
                IsSuccess = true,
                ResumeId = resume.Id,
                Message = "Resume uploaded and parsed successfully!"
            };
        }
        catch (Exception ex)
        {
            // Clean up file
            if (File.Exists(filePath))
            {
                File.Delete(filePath);
            }
            return new ResumeUploadResponseDto { IsSuccess = false, Message = $"Database error: {ex.Message}" };
        }
    }

    private string ParseFile(string path, string extension)
    {
        if (extension == ".pdf")
        {
            return ExtractTextFromPdf(path);
        }
        else if (extension == ".docx")
        {
            return ExtractTextFromDocx(path);
        }
        throw new NotSupportedException("Unsupported file type");
    }

    private string ExtractTextFromPdf(string path)
    {
        var textBuilder = new StringBuilder();
        using (var pdf = PdfDocument.Open(path))
        {
            foreach (var page in pdf.GetPages())
            {
                textBuilder.AppendLine(page.Text);
            }
        }
        return textBuilder.ToString();
    }

    private string ExtractTextFromDocx(string path)
    {
        var textBuilder = new StringBuilder();
        using (var wordDocument = WordprocessingDocument.Open(path, false))
        {
            var body = wordDocument.MainDocumentPart?.Document?.Body;
            if (body != null)
            {
                foreach (var paragraph in body.Descendants<Paragraph>())
                {
                    var text = paragraph.InnerText;
                    if (!string.IsNullOrWhiteSpace(text))
                    {
                        textBuilder.AppendLine(text);
                    }
                }
            }
        }
        return textBuilder.ToString();
    }

    private int CalculateBasicScore(string text)
    {
        // Placeholder scoring: Count key industry words to return a mock score
        var keywords = new[] { "experience", "education", "skills", "projects", "languages", "leadership" };
        int matches = 0;
        foreach (var word in keywords)
        {
            if (text.Contains(word, StringComparison.OrdinalIgnoreCase))
            {
                matches++;
            }
        }
        return Math.Min(100, 40 + (matches * 10)); // Base 40, +10 per keyword found
    }

    public async Task<IEnumerable<ResumeHistoryDto>> GetRecentResumesAsync(string userId)
    {
        return await _context.Resumes
            .Where(r => r.UserId == userId)
            .OrderByDescending(r => r.UploadedAt)
            .Take(3)
            .Select(r => new ResumeHistoryDto
            {
                Id = r.Id,
                FileName = r.OriginalFileName,
                ResumeScore = r.ResumeScore,
                UploadedAt = r.UploadedAt
            })
            .ToListAsync();
    }

    public async Task<bool> DeleteResumeAsync(string id, string userId)
    {
        var resume = await _context.Resumes.FirstOrDefaultAsync(r => r.Id == id && r.UserId == userId);
        if (resume == null) return false;

        var fullPath = Path.Combine(_environment.WebRootPath, resume.FilePath);
        try
        {
            if (File.Exists(fullPath))
            {
                File.Delete(fullPath);
            }
        }
        catch
        {
            // Log warning, continue deleting from DB
        }

        _context.Resumes.Remove(resume);
        
        // If there are no resumes left, update profile status to Not Uploaded
        var hasOtherResumes = await _context.Resumes.AnyAsync(r => r.UserId == userId && r.Id != id);
        if (!hasOtherResumes)
        {
            var profile = await _context.UserProfiles.FirstOrDefaultAsync(p => p.UserId == userId);
            if (profile != null)
            {
                profile.ResumeStatus = "Not Uploaded";
            }
        }

        await _context.SaveChangesAsync();
        return true;
    }

    public async Task<(byte[] content, string contentType, string fileName)?> DownloadResumeAsync(string id, string userId)
    {
        var resume = await _context.Resumes.FirstOrDefaultAsync(r => r.Id == id && r.UserId == userId);
        if (resume == null) return null;

        var fullPath = Path.Combine(_environment.WebRootPath, resume.FilePath);
        if (!File.Exists(fullPath)) return null;

        var content = await File.ReadAllBytesAsync(fullPath);
        var contentType = Path.GetExtension(fullPath).ToLowerInvariant() switch
        {
            ".pdf" => "application/pdf",
            ".docx" => "application/vnd.openxmlformats-officedocument.wordprocessingml.document",
            _ => "application/octet-stream"
        };

        return (content, contentType, resume.OriginalFileName);
    }
}
