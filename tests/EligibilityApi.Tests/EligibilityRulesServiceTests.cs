using EligibilityApi.Services;
using Xunit;

namespace EligibilityApi.Tests;

/// <summary>
/// Unit tests for the pure eligibility-rules logic. No database or web
/// host is involved — the service is testable in isolation by design.
/// </summary>
public class EligibilityRulesServiceTests
{
    private readonly EligibilityRulesService _rules = new();

    [Theory]
    [InlineData("SNAP", 1, 1580)]
    [InlineData("SNAP", 4, 3230)]      // 1580 + 3 * 550
    [InlineData("Medicaid", 2, 2282)]  // 1732 + 550
    [InlineData("CHIP", 5, 4800)]      // 2600 + 4 * 550
    [InlineData("snap", 1, 1580)]      // program code is case-insensitive
    public void IncomeLimit_ScalesWithHouseholdSize(string program, int household, decimal expected)
    {
        Assert.Equal(expected, _rules.IncomeLimit(program, household));
    }

    [Fact]
    public void Evaluate_IncomeBelowLimit_IsEligible()
    {
        var result = _rules.Evaluate("SNAP", householdSize: 4, monthlyIncome: 2100m);

        Assert.True(result.IsEligible);
        Assert.Equal(3230m, result.IncomeLimit);
    }

    [Fact]
    public void Evaluate_IncomeExactlyAtLimit_IsEligible()
    {
        var result = _rules.Evaluate("TANF", householdSize: 1, monthlyIncome: 900m);

        Assert.True(result.IsEligible);
    }

    [Fact]
    public void Evaluate_IncomeAboveLimit_IsNotEligible()
    {
        var result = _rules.Evaluate("Medicaid", householdSize: 2, monthlyIncome: 3400m);

        Assert.False(result.IsEligible);
        Assert.Contains("exceeds", result.Reason);
    }

    [Fact]
    public void Evaluate_UnknownProgram_Throws()
    {
        Assert.Throws<ArgumentException>(
            () => _rules.Evaluate("UNKNOWN", householdSize: 2, monthlyIncome: 1000m));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void IncomeLimit_InvalidHouseholdSize_Throws(int household)
    {
        Assert.Throws<ArgumentOutOfRangeException>(
            () => _rules.IncomeLimit("SNAP", household));
    }

    [Fact]
    public void Evaluate_NegativeIncome_Throws()
    {
        Assert.Throws<ArgumentOutOfRangeException>(
            () => _rules.Evaluate("SNAP", householdSize: 2, monthlyIncome: -1m));
    }

    [Theory]
    [InlineData("SNAP", true)]
    [InlineData(" medicaid ", true)]
    [InlineData("UNKNOWN", false)]
    [InlineData("", false)]
    [InlineData(null, false)]
    public void IsKnownProgram_ValidatesCode(string? program, bool expected)
    {
        Assert.Equal(expected, _rules.IsKnownProgram(program));
    }
}
