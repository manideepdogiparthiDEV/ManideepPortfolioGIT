namespace EligibilityApi.Models;

/// <summary>
/// A benefits eligibility case. Sample/fictional data only.
/// Mirrors dbo.EligibilityCase in db/01-create-tables.sql.
/// </summary>
public class EligibilityCase
{
    public int Id { get; set; }

    /// <summary>External case number, e.g. "CASE-1001". Unique.</summary>
    public string CaseNumber { get; set; } = string.Empty;

    public string ApplicantName { get; set; } = string.Empty;

    /// <summary>Program code, e.g. SNAP, Medicaid, TANF, CHIP.</summary>
    public string ProgramCode { get; set; } = string.Empty;

    public int HouseholdSize { get; set; }

    public decimal MonthlyIncome { get; set; }

    /// <summary>Pending, Approved, Denied, or UnderReview.</summary>
    public string Status { get; set; } = CaseStatuses.Pending;

    public DateTime SubmittedOnUtc { get; set; } = DateTime.UtcNow;

    public DateTime? DecidedOnUtc { get; set; }
}

public static class CaseStatuses
{
    public const string Pending = "Pending";
    public const string Approved = "Approved";
    public const string Denied = "Denied";
    public const string UnderReview = "UnderReview";

    public static readonly string[] All = { Pending, Approved, Denied, UnderReview };

    public static bool IsValid(string? status) =>
        status is not null && All.Contains(status, StringComparer.OrdinalIgnoreCase);

    public static string Normalize(string status) =>
        All.First(s => string.Equals(s, status, StringComparison.OrdinalIgnoreCase));
}
