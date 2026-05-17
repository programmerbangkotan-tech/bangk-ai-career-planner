using System.Text.Json;
using bangko_ai_career_planner.Models;
using bangko_ai_career_planner.Services;
using Microsoft.AspNetCore.Mvc;

namespace bangko_ai_career_planner.Controllers.Api;

[Route("api/questionnaire")]
[ApiController]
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

    /// <summary>
    /// POST /api/questionnaire/initial
    /// Stage 1: Submit general screening answers, get AI-generated follow-up questions.
    /// </summary>
    [HttpPost("initial")]
    public async Task<IActionResult> SubmitInitial([FromBody] GeneralScreeningRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.Username) || string.IsNullOrWhiteSpace(request.Email))
            return BadRequest(new { error = "Username and email are required" });

        if (request.Answers is null || request.Answers.Count == 0)
            return BadRequest(new { error = "At least one answer is required" });

        try
        {
            // Ensure user exists in database
            var user = await _planService.EnsureUserAsync(request.Username, request.Email);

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
        if (request.Answers is null || request.Answers.Count == 0)
            return BadRequest(new { error = "At least one answer is required" });

        try
        {
            // Load the plan from stage 1
            var plan = await _planService.GetPlanByIdAsync(request.PlanId);
            if (plan is null)
                return NotFound(new { error = "Plan not found. Please start the questionnaire again." });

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
    /// GET /api/questionnaire/history?email=xxx — Get all plans for a user by email.
    /// </summary>
    [HttpGet("history")]
    public async Task<IActionResult> GetHistory([FromQuery] string email)
    {
        if (string.IsNullOrWhiteSpace(email))
            return BadRequest(new { error = "Email is required" });

        try
        {
            var user = await _planService.GetUserByEmailAsync(email);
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
            _logger.LogError(ex, "Error fetching history for {Email}", email);
            return StatusCode(500, new { error = "An unexpected error occurred." });
        }
    }
}