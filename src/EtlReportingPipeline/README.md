# EtlReportingPipeline

.NET 8 console ETL sample (fictional data) implementing the same design used
in SSIS packages, in runnable C# — **not** a fake `.dtsx`. The SSIS/SSRS
mapping is documented in [`docs/ssis-ssrs-notes.md`](docs/ssis-ssrs-notes.md).

## Run

```bash
dotnet run --project src/EtlReportingPipeline
# optional: dotnet run --project src/EtlReportingPipeline -- <inputCsv> <outputDir>
```

## What it does

1. **Extract** — reads `data/sample-extract.csv` (eligibility case extract
   with legacy status codes, a duplicate case, and intentionally bad rows).
2. **Transform** — validates each row (program code, household size, income,
   date), maps legacy status codes (`A`/`APP` → Approved, `R` → UnderReview,
   …), de-duplicates by `CaseNumber` keeping the latest submission, and
   routes invalid rows to `reports/rejects.csv` **with reasons** (the SSIS
   error-output pattern) instead of failing the batch.
3. **Load / report** — writes `reports/summary.json` and
   `reports/summary-by-program.csv` (cases, average income, average
   household size by program × status). Row counts reconcile:
   read = loaded + rejected + duplicates removed.
   [`db/merge-upsert.sql`](db/merge-upsert.sql) shows the idempotent SQL
   Server `MERGE` load into `dbo.EligibilityCase`.

## SSIS / SSRS

- [`docs/ssis-ssrs-notes.md`](docs/ssis-ssrs-notes.md) — step-by-step mapping
  of this pipeline to SSIS (Flat File Source, Lookup, Conditional Split,
  error output, staging + MERGE, SSISDB logging, parameters/environments,
  SQL Agent scheduling) and the SSRS report design.
- [`docs/case-summary-report.rdl`](docs/case-summary-report.rdl) — minimal
  parameterized SSRS report definition sketch (date parameters, tablix over
  `dbo.usp_CaseSummaryByProgram`) to open in Report Builder/SSDT.
