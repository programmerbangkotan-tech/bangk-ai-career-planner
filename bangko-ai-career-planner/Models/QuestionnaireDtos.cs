using System.Text.Json.Serialization;

namespace bangko_ai_career_planner.Models;

/// <summary>
/// DTO received from the frontend for stage-1 general screening submission.
/// </summary>
public class GeneralScreeningRequest
{
    [JsonPropertyName("username")]
    public string Username { get; set; } = string.Empty;

    [JsonPropertyName("email")]
    public string Email { get; set; } = string.Empty;

    [JsonPropertyName("answers")]
    public List<AnswerItem> Answers { get; set; } = new();
}

/// <summary>
/// DTO for follow-up question submission (stage 2).
/// </summary>
public class FollowUpRequest
{
    [JsonPropertyName("planId")]
    public int PlanId { get; set; }

    [JsonPropertyName("answers")]
    public List<AnswerItem> Answers { get; set; } = new();
}

/// <summary>
/// A single Q&A pair.
/// </summary>
public class AnswerItem
{
    [JsonPropertyName("question")]
    public string Question { get; set; } = string.Empty;

    [JsonPropertyName("answer")]
    public string Answer { get; set; } = string.Empty;
}

/// <summary>
/// AI response with follow-up questions.
/// </summary>
public class AiFollowUpResponse
{
    [JsonPropertyName("questions")]
    public List<string> Questions { get; set; } = new();
}

/// <summary>
/// Final AI-generated career plan result.
/// </summary>
public class CareerPlanResult
{
    [JsonPropertyName("title")]
    public string Title { get; set; } = string.Empty;

    [JsonPropertyName("roadmapMarkdown")]
    public string RoadmapMarkdown { get; set; } = string.Empty;

    [JsonPropertyName("flowchartCode")]
    public string FlowchartCode { get; set; } = string.Empty;
}