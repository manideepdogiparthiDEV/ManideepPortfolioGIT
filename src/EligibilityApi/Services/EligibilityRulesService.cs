namespace EligibilityApi.Services;

/// <summary>Outcome of an eligibility rule evaluation.</summary>
public record EligibilityResult(bool IsEligible, string Reason, decimal IncomeLimit);

/// <summary>
/// Pure eligibility-rules logic (no database, no I/O) so it can be unit
/// tested directly — see tests/EligibilityApi.Tests.
///
/// Simplified demonstration rules based on a household-size income limit:
/// a household is likely eligible when monthly income is at or below the
/// program limit for its size. Real programs have additional categorical,
/// asset, and residency rules that are out of scope for this sample.
/// </summary>
public class EligibilityRulesService
{
    // Monthly income limit for a household of 1, by program (sample figures).
    private static readonly Dictionary<string, decimal> BaseLimits =
        new(StringComparer.OrdinalIgnoreCase)
        {
            ["SNAP"] = 1580m,
            ["Medicaid"] = 1732m,
            ["TANF"] = 900m,
            ["CHIP"] = 2600m,
        };

    // Additional limit per extra household member.
    private const decimal PerAdditionalMember = 550m;

    public IReadOnlyCollection<string> KnownPrograms => BaseLimits.Keys;

    public bool IsKnownProgram(string? programCode) =>
        programCode is not null && BaseLimits.ContainsKey(programCode.Trim());

    /// <summary>Monthly income limit for a program + household size.</summary>
    public decimal IncomeLimit(string programCode, int householdSize)
    {
        if (!IsKnownProgram(programCode))
            throw new ArgumentException($"Unknown program code '{programCode}'.", nameof(programCode));
        if (householdSize < 1)
            throw new ArgumentOutOfRangeException(nameof(householdSize), "Household size must be at least 1.");

        return BaseLimits[programCode.Trim()] + (householdSize - 1) * PerAdditionalMember;
    }

    public EligibilityResult Evaluate(string programCode, int householdSize, decimal monthlyIncome)
    {
        if (monthlyIncome < 0)
            throw new ArgumentOutOfRangeException(nameof(monthlyIncome), "Monthly income cannot be negative.");

        var limit = IncomeLimit(programCode, householdSize);
        return monthlyIncome <= limit
            ? new EligibilityResult(true,
                $"Monthly income {monthlyIncome:C0} is at or below the {programCode} limit of {limit:C0} for a household of {householdSize}.",
                limit)
            : new EligibilityResult(false,
                $"Monthly income {monthlyIncome:C0} exceeds the {programCode} limit of {limit:C0} for a household of {householdSize}.",
                limit);
    }
}
