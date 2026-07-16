namespace RequestHub.Domain.Entities;

/// <summary>
/// Lifecycle of a <see cref="Request"/>. Persisted as a string (see the EF configuration's
/// HasConversion&lt;string&gt;()) so the database stays readable and stable if the enum is reordered.
/// </summary>
public enum RequestStatus
{
    New,       // just submitted, not analyzed yet
    Analyzed,  // AI analysis filled in (summary/category/priority/suggested response)
    Responded, // a final response has been saved
}
