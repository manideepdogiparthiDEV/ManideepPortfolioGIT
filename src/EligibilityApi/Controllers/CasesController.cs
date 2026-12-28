using EligibilityApi.Data;
using EligibilityApi.Models;
using EligibilityApi.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace EligibilityApi.Controllers;

/// <summary>
/// Benefits eligibility cases. Errors are returned as RFC 7807
/// ProblemDetails (see Program.cs: AddProblemDetails + UseExceptionHandler).
/// </summary>
[ApiController]
[Route("api/[controller]")]
[Produces("application/json")]
public class CasesController : ControllerBase
{
    private readonly EligibilityDbContext _db;
    private readonly EligibilityRulesService _rules;

    public CasesController(EligibilityDbContext db, EligibilityRulesService rules)
    {
        _db = db;
        _rules = rules;
    }

    /// <summary>List cases, optionally filtered by status and/or program.</summary>
    [HttpGet]
    public async Task<ActionResult<IEnumerable<CaseResponse>>> GetAll(
        [FromQuery] string? status, [FromQuery] string? program, CancellationToken ct)
    {
        var query = _db.Cases.AsNoTracking();
        if (!string.IsNullOrWhiteSpace(status))
        {
            if (!CaseStatuses.IsValid(status))
                return ValidationProblemResult($"Unknown status '{status}'. Valid: {string.Join(", ", CaseStatuses.All)}.");
            var normalized = CaseStatuses.Normalize(status);
            query = query.Where(c => c.Status == normalized);
        }
        if (!string.IsNullOrWhiteSpace(program))
        {
            var code = program.Trim();
            query = query.Where(c => c.ProgramCode == code);
        }

        var cases = await query.OrderBy(c => c.Id).ToListAsync(ct);
        return Ok(cases.Select(ToResponse));
    }

    /// <summary>Get one case by id.</summary>
    [HttpGet("{id:int}")]
    public async Task<ActionResult<CaseResponse>> GetById(int id, CancellationToken ct)
    {
        var found = await _db.Cases.AsNoTracking().FirstOrDefaultAsync(c => c.Id == id, ct);
        return found is null
            ? Problem(title: "Case not found", detail: $"No eligibility case with id {id}.", statusCode: 404)
            : Ok(ToResponse(found));
    }

    /// <summary>Create a case. Returns 201 with the created case.</summary>
    [HttpPost]
    public async Task<ActionResult<CaseResponse>> Create(CreateCaseRequest request, CancellationToken ct)
    {
        if (!_rules.IsKnownProgram(request.ProgramCode))
        {
            return ValidationProblemResult(
                $"Unknown program code '{request.ProgramCode}'. Known programs: {string.Join(", ", _rules.KnownPrograms)}.");
        }

        var nextNumber = (await _db.Cases.CountAsync(ct)) + 1001;
        var created = new EligibilityCase
        {
            CaseNumber = $"CASE-{nextNumber}",
            ApplicantName = request.ApplicantName.Trim(),
            ProgramCode = request.ProgramCode.Trim(),
            HouseholdSize = request.HouseholdSize,
            MonthlyIncome = request.MonthlyIncome,
            Status = CaseStatuses.Pending,
            SubmittedOnUtc = DateTime.UtcNow,
        };

        _db.Cases.Add(created);
        await _db.SaveChangesAsync(ct);

        return CreatedAtAction(nameof(GetById), new { id = created.Id }, ToResponse(created));
    }

    /// <summary>Update a case status (caseworker decision).</summary>
    [HttpPatch("{id:int}/status")]
    public async Task<ActionResult<CaseResponse>> UpdateStatus(
        int id, UpdateStatusRequest request, CancellationToken ct)
    {
        if (!CaseStatuses.IsValid(request.Status))
            return ValidationProblemResult($"Unknown status '{request.Status}'. Valid: {string.Join(", ", CaseStatuses.All)}.");

        var found = await _db.Cases.FirstOrDefaultAsync(c => c.Id == id, ct);
        if (found is null)
            return Problem(title: "Case not found", detail: $"No eligibility case with id {id}.", statusCode: 404);

        found.Status = CaseStatuses.Normalize(request.Status);
        found.DecidedOnUtc = found.Status is CaseStatuses.Approved or CaseStatuses.Denied
            ? DateTime.UtcNow
            : null;
        await _db.SaveChangesAsync(ct);

        return Ok(ToResponse(found));
    }

    /// <summary>Delete a case.</summary>
    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id, CancellationToken ct)
    {
        var found = await _db.Cases.FirstOrDefaultAsync(c => c.Id == id, ct);
        if (found is null)
            return Problem(title: "Case not found", detail: $"No eligibility case with id {id}.", statusCode: 404);

        _db.Cases.Remove(found);
        await _db.SaveChangesAsync(ct);
        return NoContent();
    }

    private CaseResponse ToResponse(EligibilityCase c) =>
        CaseResponse.From(c, _rules.Evaluate(c.ProgramCode, c.HouseholdSize, c.MonthlyIncome));

    private ActionResult ValidationProblemResult(string detail) =>
        Problem(title: "Validation failed", detail: detail, statusCode: 400);
}
