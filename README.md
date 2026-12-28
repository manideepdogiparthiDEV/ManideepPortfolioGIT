# .NET Portfolio — Manideep Dogiparthi

Portfolio samples built to demonstrate senior full-stack .NET skills in a
government/healthcare benefits-eligibility domain: REST APIs, SQL Server,
accessible web UI (WCAG 2.1 AA / Section 508), ETL and reporting design,
CI/CD, and MCP (Model Context Protocol) tooling.

These are **portfolio samples written for demonstration** — not production
code from any employer or client, and they contain only fictional sample
data. They are designed to run anywhere with the .NET 8 SDK: no SQL Server
instance is required to run the samples (EF Core InMemory provider), while
the included SQL scripts show the equivalent SQL Server design.

## Projects

| Project | What it demonstrates | Key skills |
|---|---|---|
| [`src/EligibilityApi`](src/EligibilityApi) | ASP.NET Core 8 Web API: eligibility-case CRUD, DTO validation, ProblemDetails errors, Swagger/OpenAPI, health endpoint, seeded sample data | .NET/C#, REST APIs, EF Core, SQL Server (DDL + stored procedures in `db/`) |
| [`src/AccessibleBenefitsPortal`](src/AccessibleBenefitsPortal) | Razor Pages benefits-application form built for WCAG 2.1 AA / Section 508: skip link, landmarks, labelled controls, accessible error summary, visible focus, keyboard-friendly | HTML5, CSS, JavaScript, WCAG 2.1 AA, Section 508, JAWS/axe testing notes |
| [`src/EtlReportingPipeline`](src/EtlReportingPipeline) | .NET 8 console ETL: CSV extract → validate/transform (dedupe, status mapping, reject file) → summary JSON/CSV, plus SQL upsert script | ETL design mapped to SSIS, SSRS report design notes + minimal `.rdl` |
| [`src/McpToolsServer`](src/McpToolsServer) | MCP-style server: JSON-RPC 2.0 over stdio (`initialize`, `tools/list`, `tools/call`) exposing eligibility tools | MCP server development, JSON-RPC, AI integration |
| [`tests/EligibilityApi.Tests`](tests/EligibilityApi.Tests) | xUnit unit tests for the pure eligibility-rules logic | Unit testing, testable service design |

## How to run

Requires the [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0).

```bash
# 1) REST API  → http://localhost:5000/swagger
dotnet run --project src/EligibilityApi

# 2) Accessible portal → http://localhost:5001
dotnet run --project src/AccessibleBenefitsPortal

# 3) ETL pipeline (reads data/sample-extract.csv, writes reports/)
dotnet run --project src/EtlReportingPipeline

# 4) MCP tools server (JSON-RPC over stdio; see its README for sample messages)
dotnet run --project src/McpToolsServer

# Tests
dotnet test tests/EligibilityApi.Tests
```

## CI/CD

- **GitHub Actions**: [`.github/workflows/ci.yml`](.github/workflows/ci.yml)
  builds every project and runs the test suite on each push / pull request.
- **Azure DevOps**: [`azure-pipelines.yml`](azure-pipelines.yml) is the
  equivalent Azure Pipelines definition (restore → build → test → publish
  artifacts), included to show the same pipeline in Azure DevOps YAML.

## Background

9+ years of .NET development, including government/healthcare eligibility
systems work with SQL Server, SSIS, and SSRS, accessible front ends
(WCAG 2.1 AA / Section 508, tested with JAWS and axe), and recent MCP
server / AI-integration work. See each project's README and `docs/` folder
for design notes, including how the ETL sample maps to SSIS package design
and how accessibility is tested with JAWS and axe.
