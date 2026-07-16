using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using RequestHub.Domain.Abstractions;

namespace RequestHub.Infrastructure.Ai;

/// <summary>
/// Calls Anthropic's Messages API (POST /v1/messages) with a typed HttpClient — no SDK.
/// The HttpClient (base address + x-api-key + anthropic-version headers) is configured
/// where it's registered (Program.cs) via AddHttpClient&lt;IRequestAnalyzer, ...&gt;.
///
/// Every failure path (HTTP error, empty/garbled body, JSON parse failure) is caught,
/// logged with Serilog (through ILogger), and turned into a null result — the app never
/// crashes on a bad key or a flaky API, and the caller leaves the request untouched.
/// </summary>
public sealed class AnthropicRequestAnalyzer(
    HttpClient http,
    IConfiguration config,
    ILogger<AnthropicRequestAnalyzer> logger) : IRequestAnalyzer
{
    // Default to the current flagship model; override with "Anthropic:Model" in config.
    private readonly string _model = config["Anthropic:Model"] ?? "claude-opus-4-8";

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true,
    };

    public async Task<RequestAnalysis?> AnalyzeAsync(string title, string content, CancellationToken ct)
    {
        try
        {
            var payload = new
            {
                model = _model,
                max_tokens = 1024,
                messages = new[]
                {
                    new { role = "user", content = BuildPrompt(title, content) },
                },
            };

            using var res = await http.PostAsJsonAsync("/v1/messages", payload, ct);

            if (!res.IsSuccessStatusCode)
            {
                // Bad/expired key → 401, rate limit → 429, etc. Log and give up gracefully.
                var body = await res.Content.ReadAsStringAsync(ct);
                logger.LogWarning(
                    "Anthropic analysis request failed with {StatusCode}: {Body}",
                    (int)res.StatusCode, body);
                return null;
            }

            var message = await res.Content.ReadFromJsonAsync<AnthropicMessageResponse>(JsonOptions, ct);
            var text = message?.Content?.FirstOrDefault(b => b.Type == "text")?.Text;

            if (string.IsNullOrWhiteSpace(text))
            {
                logger.LogWarning("Anthropic response had no text content.");
                return null;
            }

            // The prompt asks for JSON only; strip a code fence if the model added one.
            var json = ExtractJson(text);
            var analysis = JsonSerializer.Deserialize<RequestAnalysis>(json, JsonOptions);

            if (analysis is null || string.IsNullOrWhiteSpace(analysis.Summary))
            {
                logger.LogWarning("Anthropic response did not parse into a valid analysis: {Text}", text);
                return null;
            }

            return analysis;
        }
        catch (Exception ex)
        {
            // Network failure, timeout, malformed JSON — never propagate to the endpoint.
            logger.LogError(ex, "AI analysis failed.");
            return null;
        }
    }

    private static string BuildPrompt(string title, string content) =>
        $$"""
        You are a support-request triage assistant. Analyze the request below and reply
        with ONLY a JSON object (no prose, no markdown, no code fences) with exactly these
        string fields:
          "summary": one or two sentences summarizing the request.
          "category": a short category label (e.g. Billing, Bug, Feature Request, Account, Other).
          "priority": exactly one of "Low", "Medium", "High".
          "suggestedResponse": a concise, helpful draft reply to the requester.

        Title: {{title}}
        Content: {{content}}
        """;

    private static string ExtractJson(string text)
    {
        var t = text.Trim();
        if (t.StartsWith("```", StringComparison.Ordinal))
        {
            var firstNewline = t.IndexOf('\n');
            if (firstNewline >= 0) t = t[(firstNewline + 1)..];
            if (t.EndsWith("```", StringComparison.Ordinal)) t = t[..^3];
        }
        return t.Trim();
    }

    // Minimal shape of the Anthropic Messages API response — only the fields we read.
    private sealed record AnthropicMessageResponse(
        [property: JsonPropertyName("content")] IReadOnlyList<ContentBlock>? Content);

    private sealed record ContentBlock(
        [property: JsonPropertyName("type")] string Type,
        [property: JsonPropertyName("text")] string? Text);
}
