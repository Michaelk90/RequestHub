using RequestHub.Domain.Abstractions;

namespace RequestHub.Tests.Integration;

/// <summary>
/// Test double for <see cref="IRequestAnalyzer"/>: returns a canned analysis so the
/// analyze endpoint's save logic can be exercised without a real API key. Simulates a
/// provider failure (returns null) when the title starts with "FAIL", to test the
/// controlled-error path.
/// </summary>
public sealed class StubRequestAnalyzer : IRequestAnalyzer
{
    public Task<RequestAnalysis?> AnalyzeAsync(string title, string content, CancellationToken ct)
    {
        if (title.StartsWith("FAIL", StringComparison.Ordinal))
            return Task.FromResult<RequestAnalysis?>(null);

        return Task.FromResult<RequestAnalysis?>(
            new RequestAnalysis(
                Summary: "Duplicate charge reported by the customer.",
                Category: "Billing",
                Priority: "High",
                SuggestedResponse: "We're sorry for the duplicate charge and will refund it within 3 business days."));
    }
}
