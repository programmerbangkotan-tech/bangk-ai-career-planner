using bangko_ai_career_planner.Models;

namespace bangko_ai_career_planner.Services;

/// <summary>
/// Abstraction for communicating with the external LLM API (Gemini / Qwen via OpenRouter).
/// </summary>
public interface IAiService
{
    /// <summary>
    /// Sends general screening answers and asks AI to generate 3-5 follow-up questions.
    /// </summary>
    Task<AiFollowUpResponse> GenerateFollowUpQuestionsAsync(List<AnswerItem> generalAnswers, CancellationToken ct = default);

    /// <summary>
    /// Sends all answers (general + follow-up) and asks AI to generate the final career plan.
    /// </summary>
    Task<CareerPlanResult> GenerateCareerPlanAsync(
        List<AnswerItem> generalAnswers,
        List<AnswerItem> followUpAnswers,
        CancellationToken ct = default);
}