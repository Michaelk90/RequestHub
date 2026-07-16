namespace RequestHub.Domain.Abstractions;

/// <summary>
/// Outbound port for AI analysis of a request. The Domain owns the contract; the
/// concrete provider (Anthropic/Claude) lives in Infrastructure, so the domain never
/// depends on an HTTP client or SDK and the analyzer can be mocked in tests.
///
/// Returns <c>null</c> when analysis fails (API error, bad response, parse failure).
/// Implementations MUST NOT throw for those cases — they log and return null so the
/// caller can leave the request in its previous state.
/// </summary>
public interface IRequestAnalyzer
{
    Task<RequestAnalysis?> AnalyzeAsync(string title, string content, CancellationToken ct);
}
