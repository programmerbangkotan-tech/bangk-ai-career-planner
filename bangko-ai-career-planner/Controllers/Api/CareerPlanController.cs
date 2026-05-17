using bangko_ai_career_planner.Models;
using bangko_ai_career_planner.Services;
using Microsoft.AspNetCore.Mvc;

namespace bangko_ai_career_planner.Controllers.Api;

[Route("api/careerplan")]
[ApiController]
public class CareerPlanController : ControllerBase
{
    private readonly ICareerPlanService _planService;

    public CareerPlanController(ICareerPlanService planService)
    {
        _planService = planService;
    }

    /// <summary>GET /api/careerplan/{id} — Get a specific plan.</summary>
    [HttpGet("{id:int}")]
    public async Task<IActionResult> GetPlan(int id)
    {
        var plan = await _planService.GetPlanByIdAsync(id);
        if (plan is null)
            return NotFound(new { error = "Plan not found" });

        return Ok(new
        {
            plan.Id,
            plan.Title,
            plan.CareerRoadmapMarkdown,
            plan.FlowchartCode,
            plan.CreatedAt,
            username = plan.User?.Username ?? "Unknown"
        });
    }
}