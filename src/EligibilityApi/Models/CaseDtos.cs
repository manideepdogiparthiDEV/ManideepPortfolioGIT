using System.ComponentModel.DataAnnotations;

namespace EligibilityApi.Models;

/// <summary>Payload for creating a case. Validated by model binding.</summary>
public class CreateCaseRequest
{
    [Required, StringLength(100, MinimumLength = 1)]
    public string ApplicantName { get; set; } = string.Empty;

    [Required, StringLength(20, MinimumLength = 2)]
    public string ProgramCode { get; set; } = string.Empty;

    [Range(1, 20)]
    public int HouseholdSize { get; set; }

    [Range(0, 100000)]
    public decimal MonthlyIncome { get; set; }
}

/// <summary>Payload for updating a case status (caseworker decision).</summary>
public class UpdateStatusRequest
{
    [Required]
    public string Status { get; set; } = string.Empty;
}

/// <summary>Case representation returned by the API.</summary>
public record CaseResponse(
    int Id,
    string CaseNumber,
    string ApplicantName,
    string ProgramCode,
    int HouseholdSize,
    decimal MonthlyIncome,
    string Status,
    DateTime SubmittedOnUtc,
    DateTime? DecidedOnUtc,
    bool LikelyEligible,
    string EligibilityReason)
{
    public static CaseResponse From(EligibilityCase c, Services.EligibilityResult result) =>
        new(c.Id, c.CaseNumber, c.ApplicantName, c.ProgramCode, c.HouseholdSize,
            c.MonthlyIncome, c.Status, c.SubmittedOnUtc, c.DecidedOnUtc,
            result.IsEligible, result.Reason);
}
