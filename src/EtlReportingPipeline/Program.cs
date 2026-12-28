using System.Globalization;
using System.Text.Json;

// EtlReportingPipeline — portfolio sample ETL (fictional data).
//
// Extract:  CSV eligibility extract (data/sample-extract.csv)
// Transform: validate rows, map legacy status codes, de-duplicate by
//            CaseNumber (latest SubmittedDate wins), route bad rows to a
//            reject file with reasons (the SSIS "error output" pattern).
// Load:     summary JSON + summary-by-program CSV in reports/.
//            db/merge-upsert.sql shows the SQL Server MERGE load step.
//
// Usage: dotnet run --project src/EtlReportingPipeline [inputCsv] [outputDir]

var inputPath = args.Length > 0 ? args[0] : FindDefaultInput();
if (inputPath is null || !File.Exists(inputPath))
{
    Console.Error.WriteLine("Input CSV not found. Pass a path or run from the repository root.");
    return 1;
}

var outputDir = args.Length > 1
    ? args[1]
    : Path.Combine(Path.GetDirectoryName(Path.GetFullPath(inputPath))!, "..", "reports");
Directory.CreateDirectory(outputDir);

var lines = File.ReadAllLines(inputPath);
if (lines.Length < 2)
{
    Console.Error.WriteLine("Input CSV has no data rows.");
    return 1;
}

// Simple CSV split: the sample extract contains no quoted commas.
// A production job would use a real CSV parser (or an SSIS Flat File source).
var header = lines[0].Split(',').Select(h => h.Trim()).ToArray();
int Col(string name) => Array.IndexOf(header, name);

var rejects = new List<string> { "LineNumber,Reason,RawRow" };
var valid = new List<CaseRow>();

for (var i = 1; i < lines.Length; i++)
{
    var raw = lines[i];
    if (string.IsNullOrWhiteSpace(raw))
        continue;

    var fields = raw.Split(',').Select(f => f.Trim()).ToArray();
    string Get(string name)
    {
        var idx = Col(name);
        return idx >= 0 && idx < fields.Length ? fields[idx] : string.Empty;
    }

    var errors = new List<string>();
    var caseNumber = Get("CaseNumber");
    var program = Get("ProgramCode").ToUpperInvariant();
    var statusRaw = Get("StatusRaw");

    if (string.IsNullOrWhiteSpace(caseNumber)) errors.Add("missing CaseNumber");
    if (program is not ("SNAP" or "MEDICAID" or "TANF" or "CHIP"))
        errors.Add($"unknown ProgramCode '{program}'");
    if (!int.TryParse(Get("HouseholdSize"), out var household) || household is < 1 or > 20)
        errors.Add("HouseholdSize must be 1-20");
    if (!decimal.TryParse(Get("MonthlyIncome"), NumberStyles.Number,
            CultureInfo.InvariantCulture, out var income) || income < 0)
        errors.Add("MonthlyIncome must be a non-negative number");
    if (!DateOnly.TryParseExact(Get("SubmittedDate"), "yyyy-MM-dd",
            CultureInfo.InvariantCulture, DateTimeStyles.None, out var submitted))
        errors.Add("SubmittedDate must be yyyy-MM-dd");

    var status = MapStatus(statusRaw);
    if (status is null) errors.Add($"unmapped StatusRaw '{statusRaw}'");

    if (errors.Count > 0)
    {
        rejects.Add($"{i + 1},\"{string.Join("; ", errors)}\",\"{raw.Replace("\"", "\"\"")}\"");
        continue;
    }

    valid.Add(new CaseRow(caseNumber, Get("ApplicantName"), TitleCaseProgram(program),
        household, income, status!, submitted));
}

// De-duplicate: one row per CaseNumber, latest SubmittedDate wins.
var deduped = valid
    .GroupBy(r => r.CaseNumber, StringComparer.OrdinalIgnoreCase)
    .Select(g => g.OrderByDescending(r => r.SubmittedDate).First())
    .OrderBy(r => r.CaseNumber, StringComparer.OrdinalIgnoreCase)
    .ToList();
var duplicatesRemoved = valid.Count - deduped.Count;

var byProgramStatus = deduped
    .GroupBy(r => new { r.ProgramCode, r.Status })
    .Select(g => new
    {
        program = g.Key.ProgramCode,
        status = g.Key.Status,
        caseCount = g.Count(),
        avgMonthlyIncome = Math.Round(g.Average(r => r.MonthlyIncome), 2),
        avgHouseholdSize = Math.Round(g.Average(r => (decimal)r.HouseholdSize), 2),
    })
    .OrderBy(x => x.program).ThenBy(x => x.status)
    .ToList();

var summary = new
{
    generatedOnUtc = DateTime.UtcNow.ToString("yyyy-MM-ddTHH:mm:ssZ", CultureInfo.InvariantCulture),
    inputFile = Path.GetFileName(inputPath),
    rowsRead = lines.Length - 1,
    rowsRejected = rejects.Count - 1,
    duplicatesRemoved,
    casesLoaded = deduped.Count,
    byProgramStatus,
};

var jsonPath = Path.Combine(outputDir, "summary.json");
File.WriteAllText(jsonPath,
    JsonSerializer.Serialize(summary, new JsonSerializerOptions { WriteIndented = true }));

var csvPath = Path.Combine(outputDir, "summary-by-program.csv");
var csvLines = new List<string> { "ProgramCode,Status,CaseCount,AvgMonthlyIncome,AvgHouseholdSize" };
csvLines.AddRange(byProgramStatus.Select(x =>
    string.Create(CultureInfo.InvariantCulture,
        $"{x.program},{x.status},{x.caseCount},{x.avgMonthlyIncome:0.00},{x.avgHouseholdSize:0.00}")));
File.WriteAllLines(csvPath, csvLines);

var rejectPath = Path.Combine(outputDir, "rejects.csv");
File.WriteAllLines(rejectPath, rejects);

Console.WriteLine($"Read {summary.rowsRead} rows: {deduped.Count} cases loaded, " +
                  $"{duplicatesRemoved} duplicate(s) removed, {summary.rowsRejected} rejected.");
Console.WriteLine($"Wrote {Path.GetFullPath(jsonPath)}");
Console.WriteLine($"Wrote {Path.GetFullPath(csvPath)}");
Console.WriteLine($"Wrote {Path.GetFullPath(rejectPath)}");
return 0;

static string? MapStatus(string raw) => raw.Trim().ToUpperInvariant() switch
{
    "A" or "APPROVED" or "APP" => "Approved",
    "D" or "DENIED" or "DEN" => "Denied",
    "P" or "PENDING" or "PEN" => "Pending",
    "R" or "REVIEW" or "UNDERREVIEW" or "UNDER REVIEW" => "UnderReview",
    _ => null,
};

static string TitleCaseProgram(string upper) => upper switch
{
    "MEDICAID" => "Medicaid",
    _ => upper, // SNAP, TANF, CHIP stay upper-case
};

static string? FindDefaultInput()
{
    string[] candidates =
    {
        Path.Combine("data", "sample-extract.csv"),
        Path.Combine("src", "EtlReportingPipeline", "data", "sample-extract.csv"),
        Path.Combine(AppContext.BaseDirectory, "data", "sample-extract.csv"),
    };
    return candidates.FirstOrDefault(File.Exists);
}

internal record CaseRow(
    string CaseNumber,
    string ApplicantName,
    string ProgramCode,
    int HouseholdSize,
    decimal MonthlyIncome,
    string Status,
    DateOnly SubmittedDate);
