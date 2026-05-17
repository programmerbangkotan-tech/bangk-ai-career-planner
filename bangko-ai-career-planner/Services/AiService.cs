using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using bangko_ai_career_planner.Models;

namespace bangko_ai_career_planner.Services;

/// <summary>
/// Communicates with the OpenRouter API (supports Gemini, Qwen, GPT, etc.)
/// Configure the endpoint, model, and API key in appsettings.json under "AiSettings".
/// </summary>
public class AiService : IAiService
{
    private readonly HttpClient _httpClient;
    private readonly ILogger<AiService> _logger;
    private readonly AiSettings _settings;

    public AiService(HttpClient httpClient, IConfiguration configuration, ILogger<AiService> logger)
    {
        _httpClient = httpClient;
        _logger = logger;
        _settings = configuration.GetSection("AiSettings").Get<AiSettings>()
                    ?? new AiSettings();
    }

    public async Task<AiFollowUpResponse> GenerateFollowUpQuestionsAsync(
        List<AnswerItem> generalAnswers, CancellationToken ct = default)
    {
        var prompt = BuildFollowUpPrompt(generalAnswers);
        var responseText = await CallLlmAsync(prompt, ct);
        var jsonText = CleanJsonResponse(responseText);

        // Attempt to parse as JSON; fallback to splitting by newlines
        try
        {
            var parsed = JsonSerializer.Deserialize<AiFollowUpResponse>(
                jsonText,
                new JsonSerializerOptions { PropertyNameCaseInsensitive = true });

            if (parsed?.Questions is { Count: > 0 })
                return parsed;
        }
        catch (JsonException ex)
        {
            _logger.LogWarning(ex, "AI response was not valid JSON after cleanup, falling back to line parsing");
        }

        // Fallback: treat each non-empty line as a question
        var questions = responseText
            .Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Where(l => l.Length > 5)
            .Take(5)
            .ToList();

        return new AiFollowUpResponse { Questions = questions.Count > 0 ? questions : GetDefaultQuestions() };
    }

    public async Task<CareerPlanResult> GenerateCareerPlanAsync(
        List<AnswerItem> generalAnswers,
        List<AnswerItem> followUpAnswers,
        CancellationToken ct = default)
    {
        var prompt = BuildCareerPlanPrompt(generalAnswers, followUpAnswers);
        var responseText = await CallLlmAsync(prompt, ct);
        var jsonText = CleanJsonResponse(responseText);

        // Try to parse as structured JSON
        try
        {
            var parsed = JsonSerializer.Deserialize<CareerPlanResult>(
                jsonText,
                new JsonSerializerOptions { PropertyNameCaseInsensitive = true });

            if (parsed is not null && !string.IsNullOrWhiteSpace(parsed.RoadmapMarkdown))
                return parsed;
        }
        catch (JsonException ex)
        {
            _logger.LogWarning(ex, "AI career plan response was not valid JSON after cleanup, using raw text");
        }

        // Fallback: treat entire response as markdown content
        return new CareerPlanResult
        {
            Title = "Career Roadmap",
            RoadmapMarkdown = responseText,
            FlowchartCode = string.Empty
        };
    }

    // ── private helpers ──────────────────────────────────────────

    /// <summary>
    /// Strips markdown code-fence markers (```json, ```, etc.) that LLMs often
    /// wrap around JSON output, so the raw JSON can be deserialised.
    /// </summary>
    private static string CleanJsonResponse(string raw)
    {
        if (string.IsNullOrWhiteSpace(raw))
            return raw;

        var trimmed = raw.Trim();

        // Remove opening ```json  or ``` (possibly with language hint)
        if (trimmed.StartsWith("```"))
        {
            var endOfFirstLine = trimmed.IndexOf('\n');
            if (endOfFirstLine > 0)
                trimmed = trimmed[(endOfFirstLine + 1)..];
            else
                trimmed = trimmed[3..];
        }

        // Remove trailing ```
        if (trimmed.EndsWith("```"))
            trimmed = trimmed[..^3];

        return trimmed.Trim();
    }

    private async Task<string> CallLlmAsync(string prompt, CancellationToken ct)
    {
        var payload = new
        {
            model = _settings.Model ?? "google/gemini-2.0-flash-001",
            messages = new[]
            {
                new { role = "system", content = BuildSystemPrompt() },
                new { role = "user", content = prompt }
            },
            max_tokens = _settings.MaxTokens
        };

        var jsonPayload = JsonSerializer.Serialize(payload);
        var content = new StringContent(jsonPayload, Encoding.UTF8, "application/json");

        _logger.LogInformation("Calling LLM at {Url} with model {Model}", _settings.ApiUrl, _settings.Model);

        var request = new HttpRequestMessage(HttpMethod.Post, _settings.ApiUrl)
        {
            Content = content
        };
        request.Headers.Add("Authorization", $"Bearer {_settings.ApiKey}");

        var response = await _httpClient.SendAsync(request, ct);
        response.EnsureSuccessStatusCode();

        var result = await response.Content.ReadFromJsonAsync<OpenRouterResponse>(cancellationToken: ct);

        var text = result?.Choices?.FirstOrDefault()?.Message?.Content ?? string.Empty;
        _logger.LogInformation("LLM response received ({Len} chars)", text.Length);

        return text;
    }

    private static string BuildSystemPrompt() =>
        """
        You are an expert career counselor AI. Your job is to help users plan their career path.
        Always respond in Indonesian language.
        CRITICAL: Return ONLY raw JSON. Do NOT wrap it in markdown code blocks (```json ... ```).
        Just output the JSON object directly — no backticks, no language hints, no extra text.

        When asked to generate follow-up questions, respond with valid JSON: {"questions": ["q1","q2","q3"]}
        When asked to generate a career plan, respond with valid JSON:
        {"title": "Plan Title", "roadmapMarkdown": "# Markdown content here...", "flowchartCode": "```mermaid\ngraph TD\n...```"}
        """;

    private static string BuildFollowUpPrompt(List<AnswerItem> answers)
    {
        var sb = new StringBuilder();
        sb.AppendLine("Berikut adalah jawaban screening umum dari pengguna:");
        sb.AppendLine();
        foreach (var a in answers)
            sb.AppendLine($"- {a.Question}: {a.Answer}");

        sb.AppendLine();
        sb.AppendLine("Berdasarkan jawaban di atas, buatkan 3-5 pertanyaan pendalaman yang spesifik untuk membantu memahami minat, keterampilan, dan tujuan karier pengguna.");
        sb.AppendLine("Kembalikan dalam format JSON: {\"questions\": [\"pertanyaan1\", \"pertanyaan2\", ...]}");
        return sb.ToString();
    }

	//private static string BuildCareerPlanPrompt(List<AnswerItem> general, List<AnswerItem> followUp)
	//{
	//    var sb = new StringBuilder();
	//    sb.AppendLine("Berikut adalah hasil screening karier pengguna:");

	//    sb.AppendLine();
	//    sb.AppendLine("=== Jawaban Screening Umum ===");
	//    foreach (var a in general)
	//        sb.AppendLine($"- {a.Question}: {a.Answer}");

	//    sb.AppendLine();
	//    sb.AppendLine("=== Jawaban Pendalaman ===");
	//    foreach (var a in followUp)
	//        sb.AppendLine($"- {a.Question}: {a.Answer}");

	//    sb.AppendLine();
	//    sb.AppendLine("Berdasarkan semua jawaban di atas, buatkan rencana karier yang komprehensif.");
	//    sb.AppendLine("Kembalikan dalam format JSON dengan struktur berikut:");
	//    sb.AppendLine("{\"title\": \"Judul Rencana Karier\",");
	//    sb.AppendLine("{\"step\": \" [\"q1\",\"q2\",\"dst\"]\",");
	//    sb.AppendLine(" \"roadmapMarkdown\": \"# **Nama Rencana**\\n\\n## Ringkasan\\n...\\n\\n## Langkah 1\\n...\\n\\n## Langkah 2\\n...\",");
	//    sb.AppendLine(" \"flowchartCode\": \"```mermaid\\ngraph TD\\n    A[Mulai] --> B[Langkah 1]\\n    B --> C[Langkah 2]\\n    C --> D[Tujuan]\\n```\"}");
	//    sb.AppendLine();
	//    sb.AppendLine("Pastikan roadmapMarkdown berisi teks Markdown yang lengkap dengan heading, bold, dan bullet points.");
	//    sb.AppendLine("Pastikan flowchartCode berisi kode Mermaid.js yang valid.");
	//    return sb.ToString();
	//}

	public static string BuildCareerPlanPrompt(List<AnswerItem> general, List<AnswerItem> followUp)
	{
		var sb = new StringBuilder();
		sb.AppendLine("Berikut adalah hasil screening karier pengguna:");

		sb.AppendLine();
		sb.AppendLine("=== Jawaban Screening Umum ===");
		foreach (var a in general)
			sb.AppendLine($"- {a.Question}: {a.Answer}");

		sb.AppendLine();
		sb.AppendLine("=== Jawaban Pendalaman ===");
		foreach (var a in followUp)
			sb.AppendLine($"- {a.Question}: {a.Answer}");

		sb.AppendLine();
		sb.AppendLine("Berdasarkan semua jawaban di atas, buatkan rencana karier yang komprehensif.");
		sb.AppendLine("Kembalikan respon murni dalam format JSON valid tanpa tambahan teks pembuka/penutup markdown di luar JSON. Struktur JSON harus persis seperti ini:");

		// Memperbaiki struktur skema JSON agar valid dan tidak membingungkan AI
		sb.AppendLine("{");
		sb.AppendLine("  \"title\": \"Judul Rencana Karier\",");
		sb.AppendLine("  \"roadmapMarkdown\": \"# Nama Rencana\\n\\n## Ringkasan\\n...\\n\\n## Langkah 1\\n...\",");
		sb.AppendLine("  \"flowchartCode\": \"graph TD\\n  A[Mulai] --> B[Langkah 1]\\n  B --> C[Langkah 2]\\n  C --> D[Tujuan]\"");
		sb.AppendLine("}");

		sb.AppendLine();
		sb.AppendLine("=== ATURAN SANGAT KETAT UNTUK PROPERTI 'flowchartCode' ===");
		sb.AppendLine("1. JANGAN PERNAH membungkus isi string 'flowchartCode' dengan backticks markdown seperti ```mermaid atau ```.");
		sb.AppendLine("2. Setiap baris instruksi diagram WAJIB dipisahkan dengan karakter escape newline '\\n' secara tegas.");
		sb.AppendLine("3. JANGAN PERNAH menggunakan kurung biasa ganda/bersarang di dalam deskripsi node, contoh: A(Peluang (D3)) ADALAH SALAH dan akan merusak sistem.");
		sb.AppendLine("4. Solusi aturan #3: Gunakan selalu kurung siku '[ ]' untuk menampung teks deskripsi yang mengandung tanda kurung, contoh: A[Peluang (D3)] atau B[Kualifikasi Akademik (S1)].");
		sb.AppendLine("5. Gunakan ID node berupa huruf alfabet tunggal/ganda yang sederhana (A, B, C, D, dst) untuk relasi alur.");
		sb.AppendLine("6. Pastikan tidak ada karakter enter fisik (line break nyata) di tengah-tengah deskripsi teks dalam node. Teks di dalam node harus berupa satu baris datar.");
		sb.AppendLine("7. Akhiri setiap baris instruksi relasi node dengan tanda titik koma ';' sebelum karakter '\\n'.");
		sb.AppendLine("8. Anda boleh menambahkan baris kustom 'style' di bagian paling bawah untuk mempercantik node utama (misal: style A fill:#f9f,stroke:#333;).");

		sb.AppendLine();
		sb.AppendLine("=== ATURAN UNTUK PROPERTI 'roadmapMarkdown' ===");
		sb.AppendLine("- Pastikan berisi teks Markdown yang lengkap dengan heading, bold, dan bullet points.");

		return sb.ToString();
	}

	private static List<string> GetDefaultQuestions()
    {
        return new List<string>
        {
            "Apa bidang atau industri yang paling Anda minati?",
            "Keterampilan teknis apa yang sudah Anda kuasai saat ini?",
            "Apa tujuan karier jangka panjang Anda (5-10 tahun ke depan)?",
            "Apakah Anda lebih suka bekerja secara tim atau individu?",
            "Berapa banyak waktu yang bisa Anda luangkan untuk pengembangan diri setiap minggunya?"
        };
    }
}

// ── Configuration model ──────────────────────────────────────────

public class AiSettings
{
    public string ApiUrl { get; set; } = "https://openrouter.ai/api/v1/chat/completions";
    public string ApiKey { get; set; } = string.Empty;
    public string Model { get; set; } = "google/gemini-2.0-flash-001";
    public int MaxTokens { get; set; } = 4096;
}

// ── OpenRouter API response models ───────────────────────────────

public class OpenRouterResponse
{
    [JsonPropertyName("choices")]
    public List<Choice>? Choices { get; set; }
}

public class Choice
{
    [JsonPropertyName("message")]
    public ResponseMessage? Message { get; set; }
}

public class ResponseMessage
{
    [JsonPropertyName("content")]
    public string Content { get; set; } = string.Empty;
}