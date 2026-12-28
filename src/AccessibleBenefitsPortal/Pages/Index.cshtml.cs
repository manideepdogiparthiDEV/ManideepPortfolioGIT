using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace AccessibleBenefitsPortal.Pages;

/// <summary>
/// Benefits application form. Server-side validation is the source of truth
/// (works without JavaScript); errors are shown in an accessible summary
/// plus per-field messages linked with aria-describedby.
/// </summary>
public class IndexModel : PageModel
{
    [BindProperty]
    [Display(Name = "Full name")]
    [Required(ErrorMessage = "Enter your full name.")]
    [StringLength(100, MinimumLength = 2, ErrorMessage = "Full name must be between 2 and 100 characters.")]
    public string FullName { get; set; } = string.Empty;

    [BindProperty]
    [Display(Name = "Email address")]
    [Required(ErrorMessage = "Enter your email address.")]
    [EmailAddress(ErrorMessage = "Enter an email address in the format name@example.com.")]
    public string Email { get; set; } = string.Empty;

    [BindProperty]
    [Display(Name = "Program")]
    [Required(ErrorMessage = "Select a program.")]
    public string ProgramCode { get; set; } = string.Empty;

    [BindProperty]
    [Display(Name = "Household size")]
    [Range(1, 20, ErrorMessage = "Household size must be between 1 and 20.")]
    public int? HouseholdSize { get; set; }

    [BindProperty]
    [Display(Name = "Monthly income (US dollars)")]
    [Range(0, 100000, ErrorMessage = "Monthly income must be 0 or more.")]
    public decimal? MonthlyIncome { get; set; }

    [BindProperty]
    [Display(Name = "I confirm the information provided is accurate.")]
    public bool ConfirmAccurate { get; set; }

    public IReadOnlyList<SelectListItem> Programs { get; } = new List<SelectListItem>
    {
        new("Select a program", ""),
        new("SNAP (food assistance)", "SNAP"),
        new("Medicaid (health coverage)", "Medicaid"),
        new("TANF (temporary assistance)", "TANF"),
        new("CHIP (children's health coverage)", "CHIP"),
    };

    public void OnGet()
    {
    }

    public IActionResult OnPost()
    {
        if (!ConfirmAccurate)
        {
            ModelState.AddModelError(nameof(ConfirmAccurate),
                "Confirm that the information provided is accurate before submitting.");
        }

        if (!ModelState.IsValid)
        {
            // Re-render with the accessible error summary; values are preserved.
            return Page();
        }

        // Sample only: nothing is stored. Post/Redirect/Get to confirmation.
        return RedirectToPage("/Confirmation");
    }
}
