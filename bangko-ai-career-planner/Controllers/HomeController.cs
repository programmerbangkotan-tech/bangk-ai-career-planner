using System.Diagnostics;
using bangko_ai_career_planner.Models;
using bangko_ai_career_planner.Services;
using Microsoft.AspNetCore.Mvc;

namespace bangko_ai_career_planner.Controllers;

public class HomeController : Controller
{
    private readonly ILogger<HomeController> _logger;
    private readonly ICareerPlanService _planService;

    public HomeController(ILogger<HomeController> logger, ICareerPlanService planService)
    {
        _logger = logger;
        _planService = planService;
    }

    /// <summary>Landing page — start the questionnaire or browse history.</summary>
    public IActionResult Index()
    {
        return View();
    }

    /// <summary>Stage 1: General screening questionnaire page.</summary>
    public IActionResult Questionnaire()
    {
        return View();
    }

    /// <summary>Stage 2: AI follow-up questions page.</summary>
    public IActionResult FollowUp(int planId)
    {
        ViewBag.PlanId = planId;
        return View();
    }

    /// <summary>Final result page (renders Markdown + Mermaid.js flowchart).</summary>
    public async Task<IActionResult> Result(int id)
    {
        var plan = await _planService.GetPlanByIdAsync(id);
        if (plan is null) return NotFound();

        return View(plan);
    }

    /// <summary>History of all career plans.</summary>
    public IActionResult History()
    {
        return View();
    }

    public IActionResult Privacy()
    {
        return View();
    }

    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error()
    {
        return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
    }
}