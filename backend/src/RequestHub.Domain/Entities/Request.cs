using RequestHub.Domain.Common;

namespace RequestHub.Domain.Entities;

/// <summary>
/// A support/help request submitted by a user. The AI fields (Summary, Category,
/// Priority, SuggestedResponse) are filled in later by analysis and stay null until then.
/// Singular table name ("Request"). Inherits identity + audit columns from EntityBase.
/// </summary>
public sealed class Request : EntityBase
{
    // Provided by the submitter.
    public string Title { get; set; } = default!;
    public string Content { get; set; } = default!;

    // Filled in by AI analysis (deferred — null until then).
    public string? Category { get; set; }
    public string? Priority { get; set; }
    public string? Summary { get; set; }
    public string? SuggestedResponse { get; set; }

    // Filled in when a human edits/saves the final response.
    public string? FinalResponse { get; set; }

    // Optional link to a curated Category (see the Category entity). Distinct from the
    // free-text Category string above; nullable so existing requests are unaffected.
    public long? CategoryId { get; set; }

    public RequestStatus Status { get; set; } = RequestStatus.New;
}
