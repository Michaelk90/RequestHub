using Microsoft.EntityFrameworkCore;
using RequestHub.Domain.Entities;

namespace RequestHub.Infrastructure.Persistence;

/// <summary>
/// Development-only sample data so the UI (#8/#9) and the demo have realistic Requests to
/// work with. Lives in Infrastructure because it is data access; Domain stays EF-free.
///
/// IDEMPOTENT: seeds only when the table is empty, so booting the app N times never
/// duplicates rows. It never deletes or recreates anything. Data is entirely fictitious —
/// no secrets, no real PII.
///
/// Invocation and the Development/flag guard live in Program.cs; this method just seeds.
/// </summary>
public static class AppDbSeeder
{
    public static async Task SeedAsync(this AppDbContext db, CancellationToken ct = default)
    {
        // Idempotency guard: if any Request already exists, do nothing.
        if (await db.Requests.AnyAsync(ct))
            return;

        var now = DateTime.UtcNow;

        var requests = new[]
        {
            // 1) New — freshly submitted, AI fields still null.
            new Request
            {
                PublicId = $"req_{Guid.CreateVersion7():N}",
                Title = "Password reset email never arrives",
                Content = "I clicked \"Forgot password\" three times over the last hour but no "
                    + "reset email ever shows up, not even in my spam folder. I need to get "
                    + "back into my account today.",
                Status = RequestStatus.New,
                CreatedAtUtc = now,
                UpdatedAtUtc = now,
            },

            // 2) Analyzed — AI triage filled in, no human response yet.
            new Request
            {
                PublicId = $"req_{Guid.CreateVersion7():N}",
                Title = "Charged twice for my monthly subscription",
                Content = "My card was billed $29 twice on the same day for what should be a "
                    + "single monthly plan. I've attached both charges from my statement. "
                    + "Please refund the duplicate.",
                Summary = "Customer was billed twice for a single monthly subscription and is "
                    + "requesting a refund of the duplicate charge.",
                Category = "Billing",
                Priority = "High",
                SuggestedResponse = "Thanks for flagging this. I can see the duplicate $29 "
                    + "charge and have submitted a refund for it — it should land back on your "
                    + "card within 3–5 business days. Sorry for the trouble!",
                Status = RequestStatus.Analyzed,
                CreatedAtUtc = now,
                UpdatedAtUtc = now,
            },

            // 3) Responded — analyzed AND a final response saved by a human.
            new Request
            {
                PublicId = $"req_{Guid.CreateVersion7():N}",
                Title = "App crashes when exporting a report to PDF",
                Content = "Every time I click \"Export to PDF\" on the monthly report, the app "
                    + "freezes for a few seconds and then closes with no error message. It "
                    + "happens on both my laptop and desktop.",
                Summary = "The app crashes for the user when exporting the monthly report to PDF, "
                    + "reproducible on two machines.",
                Category = "Bug",
                Priority = "Medium",
                SuggestedResponse = "Sorry about the crash. Could you tell us the app version and "
                    + "your operating system so we can reproduce it? A workaround in the meantime "
                    + "is to export to CSV and print to PDF from there.",
                FinalResponse = "Thanks for the detailed report — we reproduced the PDF export "
                    + "crash and shipped a fix in version 2.4.1. Please update and let us know if "
                    + "you still see it. As a workaround before updating, export to CSV and print "
                    + "to PDF from your browser.",
                Status = RequestStatus.Responded,
                CreatedAtUtc = now,
                UpdatedAtUtc = now,
            },
        };

        await db.Requests.AddRangeAsync(requests, ct);
        await db.SaveChangesAsync(ct);
    }
}
