using System.Security.Claims;
using System.Text.Json;
using bangko_ai_career_planner.Models;
using bangko_ai_career_planner.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace bangko_ai_career_planner.Controllers.Api;

[Route("api/questionnaire")]
[ApiController]
[Authorize]
public class QuestionnaireController : ControllerBase
{
    private readonly IAiService _ai;
    private readonly ICareerPlanService _planService;
    private readonly ILogger<QuestionnaireController> _logger;

    public QuestionnaireController(IAiService ai, ICareerPlanService planService, ILogger<QuestionnaireController> logger)
    {
        _ai = ai;
        _planService = planService;
        _logger = logger;
    }

    private string? GetCurrentClerkUserId()
    {
        return User.FindFirst(ClaimTypes.NameIdentifier)?.Value
            ?? User.FindFirst("sub")?.Value;
    }

    private string? GetCurrentUserEmail()
    {
        return User.FindFirst(ClaimTypes.Email)?.Value
            ?? User.FindFirst("email")?.Value;
    }

    /// <summary>
    /// POST /api/questionnaire/initial
    /// Stage 1: Submit general screening answers, get AI-generated follow-up questions.
    /// </summary>
    [HttpPost("initial")]
    public async Task<IActionResult> SubmitInitial([FromBody] GeneralScreeningRequest request)
    {
        var clerkUserId = GetCurrentClerkUserId();
        if (string.IsNullOrWhiteSpace(clerkUserId))
            return Unauthorized(new { error = "User tidak terautentikasi." });

        if (request.Answers is null || request.Answers.Count == 0)
            return BadRequest(new { error = "At least one answer is required" });

        try
        {
            var username = string.IsNullOrWhiteSpace(request.Username)
                ? User.Identity?.Name ?? "Pengguna"
                : request.Username;

            var email = string.IsNullOrWhiteSpace(request.Email)
                ? GetCurrentUserEmail() ?? string.Empty
                : request.Email;

            var user = await _planService.EnsureUserAsync(clerkUserId, username, email);

            // Call AI to generate follow-up questions
            var followUp = await _ai.GenerateFollowUpQuestionsAsync(request.Answers);

            // Save the general screening data as a draft plan
            var plan = new CareerPlan
            {
                UserId = user.Id,
                Title = $"Career Plan - {DateTime.UtcNow:yyyy-MM-dd HH:mm}",
                GeneralScreeningAnswers = JsonSerializer.Serialize(request.Answers),
                CreatedAt = DateTime.UtcNow
            };
            await _planService.SavePlanAsync(plan);

            return Ok(new
            {
                planId = plan.Id,
	                questions = followUp.Questions
            });
        }
        catch (HttpRequestException ex)
        {
            _logger.LogError(ex, "AI service call failed during initial screening");
            return StatusCode(502, new { error = "AI service is currently unavailable. Please try again later." });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Unexpected error during initial screening");
            return StatusCode(500, new { error = "An unexpected error occurred." });
        }
    }

    /// <summary>
    /// POST /api/questionnaire/followup
    /// Stage 2: Submit follow-up answers, get final career plan.
    /// </summary>
    [HttpPost("followup")]
    public async Task<IActionResult> SubmitFollowUp([FromBody] FollowUpRequest request)
    {
        var clerkUserId = GetCurrentClerkUserId();
        if (string.IsNullOrWhiteSpace(clerkUserId))
            return Unauthorized(new { error = "User tidak terautentikasi." });

        if (request.Answers is null || request.Answers.Count == 0)
            return BadRequest(new { error = "At least one answer is required" });

        try
        {
            var plan = await _planService.GetPlanByIdAsync(request.PlanId);
            if (plan is null)
                return NotFound(new { error = "Plan not found. Please start the questionnaire again." });

            var currentUser = await _planService.GetUserByClerkIdAsync(clerkUserId);
            if (currentUser is null || plan.UserId != currentUser.Id)
                return Unauthorized(new { error = "Access to this plan is denied." });

            var generalAnswers = JsonSerializer.Deserialize<List<AnswerItem>>(plan.GeneralScreeningAnswers)
                                ?? new List<AnswerItem>();

            // Call AI for final career plan
            var result = await _ai.GenerateCareerPlanAsync(generalAnswers, request.Answers);

            // Update the plan record
            plan.Title = result.Title;
            plan.AiFollowupQa = JsonSerializer.Serialize(request.Answers);
            plan.CareerRoadmapMarkdown = result.RoadmapMarkdown;

            plan.FlowchartCode = result.FlowchartCode;
            //plan.FlowchartCode = "graph TD\n" +
            //		  "A[Mulai] --> B[Identifikasi Peluang D3];\n" +
            //		  "B --> C[Tingkatkan Kompetensi & Pengalaman];\n" +
            //		  "C --> D[Bangun Portofolio Profesional];\n" +
            //		  "D --> E[Lamar Pekerjaan & Wawancara];\n" +
            //		  "E --> F[Pengembangan Karier Jangka Panjang];\n" +
            //		  "F --> G[Guru Vokasi Profesional];\n" +
            //		  "style A fill:#f9f,stroke:#333,stroke-width:2px;\n" +
            //		  "style G fill:#9f9,stroke:#333,stroke-width:4px;";

            await _planService.SavePlanAsync(plan);

            return Ok(new
            {
                planId = plan.Id,
                result.Title,
                result.RoadmapMarkdown,
                result.FlowchartCode
            });
        }
        catch (HttpRequestException ex)
        {
            _logger.LogError(ex, "AI service call failed during follow-up");
            return StatusCode(502, new { error = "AI service is currently unavailable. Please try again later." });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Unexpected error during follow-up");
            return StatusCode(500, new { error = "An unexpected error occurred." });
        }
    }

    /// <summary>
    /// GET /api/questionnaire/history
    /// Get all plans for the authenticated Clerk user.
    /// </summary>
    [HttpGet("history")]
    public async Task<IActionResult> GetHistory()
    {
        var clerkUserId = GetCurrentClerkUserId();
        if (string.IsNullOrWhiteSpace(clerkUserId))
            return Unauthorized(new { error = "User tidak terautentikasi." });

        try
        {
            var user = await _planService.GetUserByClerkIdAsync(clerkUserId);
            if (user is null)
                return Ok(Array.Empty<object>());

            var plans = await _planService.GetUserPlansAsync(user.Id);

            var result = plans.Select(p => new
            {
                p.Id,
                p.Title,
                p.CareerRoadmapMarkdown,
                p.CreatedAt
            }).ToList();

            return Ok(result);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error fetching history for Clerk user {ClerkId}", clerkUserId);
            return StatusCode(500, new { error = "An unexpected error occurred." });
        }
    }
}