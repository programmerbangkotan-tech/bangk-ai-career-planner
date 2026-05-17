using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace bangko_ai_career_planner.Models;

public class CareerPlan
{
    public int Id { get; set; }

    public int UserId { get; set; }

    [Required]
    [MaxLength(100)]
    public string Title { get; set; } = string.Empty;

    /// <summary>Serialized JSON of general screening answers</summary>
    [Required]
    public string GeneralScreeningAnswers { get; set; } = string.Empty;

    /// <summary>Serialized JSON of AI follow-up Q&A</summary>
    public string? AiFollowupQa { get; set; }

    /// <summary>Career roadmap in Markdown format from AI</summary>
    public string? CareerRoadmapMarkdown { get; set; }

    /// <summary>Mermaid.js flowchart code from AI</summary>
    /// 
    public string? FlowchartCode { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    [ForeignKey(nameof(UserId))]
    public User? User { get; set; }
}