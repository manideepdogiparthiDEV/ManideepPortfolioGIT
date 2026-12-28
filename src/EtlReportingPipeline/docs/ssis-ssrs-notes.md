# SSIS / SSRS design notes

This project is a **C# ETL sample** — it is not a fake `.dtsx` package. It
implements the same design I use in SSIS so the logic can be reviewed and
run without SQL Server / SSDT. Below is the mapping, plus the SSRS report
design that consumes the loaded data.

## How this maps to an SSIS package

| This sample (C#) | SSIS equivalent |
|---|---|
| Read `data/sample-extract.csv` | Flat File Source (or OLE DB Source for a database extract) with a connection manager; file path from a package parameter / environment variable |
| Header/column mapping | Flat File connection manager column definitions; data types set explicitly (no implicit string-everything) |
| Row validation (program codes, ranges, dates) | Derived Column + Conditional Split, or a Script Component for multi-rule validation |
| Status-code mapping (`A`→Approved, …) | Lookup transformation against a reference table (preferred over hard-coded expressions — codes change without a redeploy), or Derived Column `CASE` expression for a small stable set |
| Reject rows → `reports/rejects.csv` with reasons | **Error output** on the source/transformations redirected to a Flat File Destination (or an `etl.RejectRow` table) with `ErrorCode`/`ErrorColumn` plus a human-readable reason column; package does not fail on bad rows |
| De-duplicate by CaseNumber, latest wins | Sort transformation (remove duplicates) or, preferably, load to staging and de-dupe in T-SQL with `ROW_NUMBER() OVER (PARTITION BY CaseNumber ORDER BY SubmittedDate DESC)` |
| Summary JSON/CSV output | Row Count transformations into variables + Execute SQL Task writing run metrics; file outputs via Flat File Destination |
| `db/merge-upsert.sql` | OLE DB Destination (fast load) into `staging.EligibilityCase`, then Execute SQL Task running the `MERGE` upsert — idempotent, so re-running a batch is safe |
| Console run log (rows read/loaded/rejected) | SSIS logging (SQL Server log provider / `catalog.executions` in SSISDB), `OnError`/`OnWarning` event handlers, and a custom `etl.PackageRunLog` row per execution with row counts and reject counts |
| Command-line args for input/output | Package parameters + SSISDB environment references (file paths, connection strings differ per environment) |
| Exit code 0/1 | Package success/failure + SQL Agent job step outcome; failure sends an alert (Database Mail / monitoring) |
| Scheduled by hand / CI | SQL Server Agent job (or Azure Data Factory Execute SSIS Package activity) |

Design rules applied in both: staging-first loads, idempotent upserts,
rejects captured with reasons instead of failing the batch, row-count
reconciliation (read = loaded + rejected + duplicates), parameters instead
of hard-coded paths/connections, and logging sufficient to answer "what
happened in last night's run" without re-running it.

## SSRS report design — Case Summary by Program

A parameterized summary report over `dbo.EligibilityCase`, using
`dbo.usp_CaseSummaryByProgram` (see `src/EligibilityApi/db/`) as its dataset.
A minimal report definition is in
[`case-summary-report.rdl`](case-summary-report.rdl) — it is a layout sketch
to open in Report Builder/SSDT and point at a real data source, not a
deployed report.

- **Parameters:** `@FromDate`, `@ToDate` (date pickers, default: first of
  current month / today), `@ProgramCode` (multi-select dropdown from a
  distinct-values dataset, "All" included).
- **Layout:** title + parameter summary header; a matrix/tablix grouped by
  Program → Status with Case Count, Avg Monthly Income, Avg Household Size;
  program subtotals and a grand total; alternating row shading; currency
  and number formats applied in the report (not in SQL).
- **Drillthrough:** clicking a Case Count cell opens a case-detail report
  filtered by that Program + Status + date range.
- **Delivery:** subscriptions (email/PDF + Excel) for operations staff;
  rendered output checked for accessibility (header rows repeat, meaningful
  tab order) since government reports must meet Section 508 too.
- **Data source:** shared data source with stored credentials; dataset
  timeout and row limits set deliberately; report deployed via SSDT project
  or Report Manager with environment-specific data-source references.
