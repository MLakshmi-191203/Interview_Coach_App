using System.Security.Claims;
using InterviewCoach.Server.Services;
using InterviewCoach.Shared.DTOs;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;

namespace InterviewCoach.Server.Controllers;

[Authorize]
[ApiController]
[Route("api/[controller]")]
public class InterviewController : ControllerBase
{
    private readonly IInterviewService _interviewService;

    public InterviewController(IInterviewService interviewService)
    {
        _interviewService = interviewService;
    }

    [HttpPost("start")]
    [ProducesResponseType(typeof(InterviewSessionDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> StartInterview(InterviewSetupDto setup)
    {
        var userId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        if (string.IsNullOrEmpty(userId))
        {
            return Unauthorized();
        }

        if (!ModelState.IsValid)
        {
            return BadRequest(ModelState);
        }

        try
        {
            var result = await _interviewService.StartInterviewAsync(setup, userId);
            return Ok(result);
        }
        catch (Exception ex)
        {
            return StatusCode(500, $"An error occurred while generating interview: {ex.Message}");
        }
    }

    [HttpGet("{sessionId}")]
    [ProducesResponseType(typeof(InterviewSessionDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> GetSession(string sessionId)
    {
        var userId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        if (string.IsNullOrEmpty(userId))
        {
            return Unauthorized();
        }

        var result = await _interviewService.GetSessionAsync(sessionId, userId);
        if (result == null)
        {
            return NotFound("Interview session not found.");
        }

        return Ok(result);
    }

    [HttpGet("{sessionId}/result")]
    [ProducesResponseType(typeof(InterviewResultDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> GetSessionResult(string sessionId)
    {
        var userId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        if (string.IsNullOrEmpty(userId))
        {
            return Unauthorized();
        }

        var result = await _interviewService.GetSessionResultAsync(sessionId, userId);
        if (result == null)
        {
            return NotFound("Interview result not found.");
        }

        return Ok(result);
    }

    [HttpPost("submit/{sessionId}")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> SubmitAnswers(string sessionId, List<InterviewAnswerDto> answers)
    {
        var userId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        if (string.IsNullOrEmpty(userId))
        {
            return Unauthorized();
        }

        if (answers == null || !answers.Any())
        {
            return BadRequest("Answers are required.");
        }

        var success = await _interviewService.SubmitAnswersAsync(sessionId, answers, userId);
        if (!success)
        {
            return BadRequest("Failed to submit answers. Session may not exist or belong to you.");
        }

        return Ok(new { Message = "Answers submitted successfully!" });
    }
}
