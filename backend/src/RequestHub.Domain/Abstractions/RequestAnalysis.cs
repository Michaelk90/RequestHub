namespace RequestHub.Domain.Abstractions;

/// <summary>
/// The result of analyzing a support request with AI. All four fields are produced
/// by the analyzer; the entity's matching columns are nullable until analysis runs.
/// </summary>
public sealed record RequestAnalysis(
    string Summary,
    string Category,
    string Priority,
    string SuggestedResponse);
