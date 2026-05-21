using System.Text.Json;
using System.ClientModel;
using Azure.AI.OpenAI;
using OpenAI.Chat;
using InterviewCoach.Server.Data;
using InterviewCoach.Shared.DTOs;
using InterviewCoach.Shared.Models;
using Microsoft.EntityFrameworkCore;

namespace InterviewCoach.Server.Services;

public class InterviewService : IInterviewService
{
    private readonly ApplicationDbContext _context;
    private readonly IConfiguration _configuration;
    private readonly ILogger<InterviewService> _logger;

    public InterviewService(ApplicationDbContext context, IConfiguration configuration, ILogger<InterviewService> logger)
    {
        _context = context;
        _configuration = configuration;
        _logger = logger;
    }

    public async Task<InterviewSessionDto> StartInterviewAsync(InterviewSetupDto setup, string userId)
    {
        List<(string QuestionText, string SuggestedAnswer)> generatedQuestions = new();

        var apiKey = _configuration["AzureOpenAI:ApiKey"];
        var endpoint = _configuration["AzureOpenAI:Endpoint"];
        var deploymentName = _configuration["AzureOpenAI:DeploymentName"] ?? "gpt-4o";

        bool openAiConfigured = !string.IsNullOrEmpty(apiKey) && 
                                !string.IsNullOrEmpty(endpoint) && 
                                !apiKey.Contains("your-api-key") && 
                                !endpoint.Contains("your-resource");

        if (openAiConfigured)
        {
            try
            {
                var azureClient = new AzureOpenAIClient(new Uri(endpoint!), new ApiKeyCredential(apiKey!));
                ChatClient chatClient = azureClient.GetChatClient(deploymentName);

                var systemPrompt = @"You are an expert technical interviewer. Generate 5 realistic interview questions based on the target role, job description, years of experience, interview type, and difficulty level provided.
For each question, also generate a concise suggested answer.
Return the output strictly as a JSON array of objects with keys ""QuestionText"" and ""SuggestedAnswer"".
Do not include any other markdown formatting, just return the raw JSON.";

                var userPrompt = $@"Role: {setup.Role}
Job Description: {setup.JobDescription}
Years of Experience: {setup.YearsOfExperience}
Interview Type: {setup.InterviewType}
Difficulty Level: {setup.Difficulty}";

                ChatCompletion completion = await chatClient.CompleteChatAsync(new List<ChatMessage>
                {
                    new SystemChatMessage(systemPrompt),
                    new UserChatMessage(userPrompt)
                });

                var responseText = completion.Content[0].Text.Trim();
                
                // Clean markdown code blocks if the AI returned them despite instructions
                if (responseText.StartsWith("```json"))
                {
                    responseText = responseText.Substring(7).Trim();
                }
                if (responseText.EndsWith("```"))
                {
                    responseText = responseText.Substring(0, responseText.Length - 3).Trim();
                }

                var parsed = JsonSerializer.Deserialize<List<OpenAiQuestionResult>>(responseText, new JsonSerializerOptions
                {
                    PropertyNameCaseInsensitive = true
                });

                if (parsed != null && parsed.Any())
                {
                    foreach (var item in parsed)
                    {
                        generatedQuestions.Add((item.QuestionText, item.SuggestedAnswer));
                    }
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to generate questions via Azure OpenAI. Falling back to local mock questions.");
            }
        }
        else
        {
            _logger.LogInformation("Azure OpenAI is not configured. Using local mock questions.");
        }

        // Fallback to mock questions if generation failed or wasn't configured
        if (!generatedQuestions.Any())
        {
            generatedQuestions = GetMockQuestions(setup);
        }

        // Create the session in the database
        var session = new InterviewSession
        {
            UserId = userId,
            Role = setup.Role,
            Experience = setup.YearsOfExperience,
            InterviewType = setup.InterviewType,
            Difficulty = setup.Difficulty,
            StartedAt = DateTime.UtcNow
        };

        foreach (var q in generatedQuestions)
        {
            session.Questions.Add(new InterviewQuestion
            {
                InterviewSessionId = session.Id,
                QuestionText = q.QuestionText,
                SuggestedAnswer = q.SuggestedAnswer
            });
        }

        _context.InterviewSessions.Add(session);
        await _context.SaveChangesAsync();

        return new InterviewSessionDto
        {
            Id = session.Id,
            Role = session.Role,
            InterviewType = session.InterviewType,
            Difficulty = session.Difficulty,
            Questions = session.Questions.Select(q => new InterviewQuestionDto
            {
                Id = q.Id,
                QuestionText = q.QuestionText
            }).ToList()
        };
    }

    public async Task<bool> SubmitAnswersAsync(string sessionId, List<InterviewAnswerDto> answers, string userId)
    {
        var session = await _context.InterviewSessions
            .Include(s => s.Questions)
            .FirstOrDefaultAsync(s => s.Id == sessionId && s.UserId == userId);

        if (session == null) return false;

        foreach (var answer in answers)
        {
            var question = session.Questions.FirstOrDefault(q => q.Id == answer.QuestionId);
            if (question != null)
            {
                question.UserAnswer = answer.UserAnswer;
                // Generate a simple mock feedback and score for verification
                question.Feedback = $"Excellent start. Your response covers basic technical concepts but could benefit from more specific examples from your past projects. Suggested answer: {question.SuggestedAnswer}";
                question.Score = new Random().Next(70, 95); // Mock score between 70 and 95
            }
        }

        await _context.SaveChangesAsync();
        return true;
    }

    public async Task<InterviewSessionDto?> GetSessionAsync(string sessionId, string userId)
    {
        var session = await _context.InterviewSessions
            .Include(s => s.Questions)
            .FirstOrDefaultAsync(s => s.Id == sessionId && s.UserId == userId);

        if (session == null) return null;

        return new InterviewSessionDto
        {
            Id = session.Id,
            Role = session.Role,
            InterviewType = session.InterviewType,
            Difficulty = session.Difficulty,
            Questions = session.Questions.Select(q => new InterviewQuestionDto
            {
                Id = q.Id,
                QuestionText = q.QuestionText
            }).ToList()
        };
    }

    public async Task<InterviewResultDto?> GetSessionResultAsync(string sessionId, string userId)
    {
        var session = await _context.InterviewSessions
            .Include(s => s.Questions)
            .FirstOrDefaultAsync(s => s.Id == sessionId && s.UserId == userId);

        if (session == null) return null;

        var questionResults = session.Questions
            .Select((q, index) => new InterviewQuestionResultDto
            {
                Id = q.Id,
                QuestionNumber = index + 1,
                QuestionText = q.QuestionText,
                UserAnswer = q.UserAnswer,
                SuggestedAnswer = q.SuggestedAnswer,
                Feedback = q.Feedback,
                Score = q.Score
            }).ToList();

        var overallScore = questionResults.Any()
            ? (int)Math.Round(questionResults.Average(q => q.Score))
            : 0;

        return new InterviewResultDto
        {
            Id = session.Id,
            Role = session.Role,
            InterviewType = session.InterviewType,
            Difficulty = session.Difficulty,
            YearsOfExperience = session.Experience,
            StartedAt = session.StartedAt,
            OverallScore = overallScore,
            Questions = questionResults
        };
    }

    private List<(string QuestionText, string SuggestedAnswer)> GetMockQuestions(InterviewSetupDto setup)
    {
        var list = new List<(string, string)>();
        var role = setup.Role.ToLowerInvariant();
        var type = setup.InterviewType.ToLowerInvariant();

        if (role.Contains("data analyst") || role.Contains("power bi"))
        {
            if (type == "technical")
            {
                list.Add(("Explain the differences between JOIN types in SQL (INNER, LEFT, RIGHT, FULL). When would you use a LEFT JOIN?", "An INNER JOIN returns records with matching values in both tables. A LEFT JOIN returns all records from the left table and matched records from the right; it is used when you want all rows from the primary table regardless of whether they have a match."));
                list.Add(("What is the difference between Star Schema and Snowflake Schema in data modeling?", "A Star Schema has a central fact table connected directly to denormalized dimension tables. A Snowflake Schema normalizes dimension tables into multiple related tables, reducing redundancy but increasing join complexity."));
                list.Add(("How would you handle missing or null data in a Power BI dashboard?", "You can handle it in Power Query by removing nulls, replacing values with defaults or averages, or leaving them if they represent valid empty states, and then handle them using DAX functions like COALESCE or IF."));
                list.Add(("Explain calculated columns vs. measures in Power BI.", "Calculated columns are evaluated row-by-row during data refresh and stored in memory. Measures are calculated on the fly based on user filters (evaluation context) and consume fewer RAM resources."));
                list.Add(("How do you perform schema validation and check for data drift in a data pipeline?", "Schema validation checks if incoming data matches a predefined schema (e.g. data types, column counts). Data drift detection compares statistical properties of data over time to detect shifts."));
            }
            else
            {
                list.Add(("Tell me about a time you had to explain a complex technical data insight to a non-technical stakeholder.", "Focus on translating metrics to business impact, avoiding technical jargon, using clear visualizations, and verifying their understanding throughout."));
                list.Add(("How do you prioritize multiple data requests from different business teams?", "Prioritize based on business impact, alignment with company objectives, urgency, and the effort required, communicating timelines transparently."));
                list.Add(("What is your approach to ensuring data quality in your dashboards?", "Build validation checks, compare totals with source databases, document data sources, and establish automated alerts for data refresh anomalies."));
                list.Add(("Describe a dashboard you built that directly drove business decision-making.", "Describe the business problem, the metrics tracked, the dashboard layout, and the action stakeholders took based on the data."));
                list.Add(("Why do you want to work as a Data Analyst at our company?", "Demonstrate understanding of the company's domain, express interest in their data-driven culture, and align your experience with their goals."));
            }
        }
        else // Default Software Engineer / General
        {
            if (type == "technical")
            {
                list.Add(("What is the difference between an abstract class and an interface in C#?", "An abstract class can contain implementation details and state (fields), and supports single inheritance. An interface is a contract containing only declarations (prior to C# 8) and supports multiple inheritance."));
                list.Add(("Explain Dependency Injection (DI) and its benefits.", "DI is a design pattern where object dependencies are injected rather than instantiated internally. It promotes loose coupling, better testability (mocking), and cleaner code organization."));
                list.Add(("What are the SOLID principles of Object-Oriented Design?", "Single Responsibility, Open/Closed, Liskov Substitution, Interface Segregation, and Dependency Inversion."));
                list.Add(("Explain the differences between client-side and server-side rendering in web frameworks.", "Client-side rendering (CSR) downloads a minimal page and runs JS in the browser to build the UI. Server-side rendering (SSR) generates full HTML on the server for each request, improving SEO and initial page load speed."));
                list.Add(("How do you optimize a slow database query in EF Core?", "Use AsNoTracking() for read-only queries, write targeted projections (Select), ensure correct indexes exist on columns used in WHERE/JOIN clauses, and avoid the N+1 query problem by eager loading related entities (.Include)."));
            }
            else if (type == "behavioral")
            {
                list.Add(("Describe a conflict you had with a team member and how you resolved it.", "Use the STAR method: describe the task, the source of conflict (e.g., technical design difference), the professional discussion/compromise, and the successful delivery."));
                list.Add(("Tell me about a time you failed to meet a deadline. What did you learn?", "Explain the causes of the delay, how you communicated with stakeholders, how you mitigated impact, and how you improved your estimation/planning for future sprints."));
                list.Add(("How do you handle technical debt when working on tight product timelines?", "Build a backlog of tech debt, discuss it in sprint planning, and allocate a consistent percentage of each sprint (e.g., 10-20%) to resolving high-impact debt."));
                list.Add(("Tell me about a difficult technical challenge you solved recently.", "Describe the problem, your debugging/research process, the technical solution, and the lessons learned."));
                list.Add(("How do you keep your technical skills up to date?", "Mention reading tech blogs, participating in community forums, taking online courses, building side projects, and reading official documentation."));
            }
            else
            {
                list.Add(("Why are you interested in this role?", "Explain your alignment with the job description, your interest in their product, and how your skills can solve their current engineering challenges."));
                list.Add(("Where do you see yourself in 5 years?", "Express a desire to grow technically (e.g., Senior, Architect) or in leadership, contributing to high-impact projects."));
                list.Add(("How do you handle criticism of your code during code reviews?", "View code reviews as learning opportunities, discuss suggestions objectively without getting defensive, and focus on codebase quality."));
                list.Add(("How do you manage stress and tight deadlines?", "Prioritize tasks, break down complex work, communicate potential delays early, and maintain a healthy work-life balance."));
                list.Add(("Do you have any questions for us?", "Ask about technical challenges the team faces, the deployment pipeline, or team culture."));
            }
        }

        // Return exactly 5 questions
        return list.Take(5).ToList();
    }

    private class OpenAiQuestionResult
    {
        public string QuestionText { get; set; } = string.Empty;
        public string SuggestedAnswer { get; set; } = string.Empty;
    }
}
