using EligibilityApi.Models;

namespace EligibilityApi.Data;

/// <summary>Seeds fictional sample cases so the API has data on first run.</summary>
public static class SeedData
{
    public static void Initialize(EligibilityDbContext db)
    {
        db.Database.EnsureCreated();
        if (db.Cases.Any())
            return;

        var now = DateTime.UtcNow;
        db.Cases.AddRange(
            new EligibilityCase
            {
                CaseNumber = "CASE-1001", ApplicantName = "Sample Applicant One",
                ProgramCode = "SNAP", HouseholdSize = 4, MonthlyIncome = 2100m,
                Status = CaseStatuses.Approved,
                SubmittedOnUtc = now.AddDays(-21), DecidedOnUtc = now.AddDays(-14),
            },
            new EligibilityCase
            {
                CaseNumber = "CASE-1002", ApplicantName = "Sample Applicant Two",
                ProgramCode = "Medicaid", HouseholdSize = 2, MonthlyIncome = 3400m,
                Status = CaseStatuses.Denied,
                SubmittedOnUtc = now.AddDays(-18), DecidedOnUtc = now.AddDays(-10),
            },
            new EligibilityCase
            {
                CaseNumber = "CASE-1003", ApplicantName = "Sample Applicant Three",
                ProgramCode = "CHIP", HouseholdSize = 5, MonthlyIncome = 3900m,
                Status = CaseStatuses.UnderReview,
                SubmittedOnUtc = now.AddDays(-6),
            },
            new EligibilityCase
            {
                CaseNumber = "CASE-1004", ApplicantName = "Sample Applicant Four",
                ProgramCode = "TANF", HouseholdSize = 3, MonthlyIncome = 1100m,
                Status = CaseStatuses.Pending,
                SubmittedOnUtc = now.AddDays(-2),
            });
        db.SaveChanges();
    }
}
