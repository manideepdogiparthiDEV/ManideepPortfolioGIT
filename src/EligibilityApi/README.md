# EligibilityApi

ASP.NET Core 8 Web API for benefits eligibility cases (portfolio sample,
fictional data).

**Demonstrates:** REST API design with controllers, DTOs with data-annotation
validation, RFC 7807 ProblemDetails error responses, EF Core data access,
Swagger/OpenAPI, health checks, seeded sample data, and a pure rules service
unit-tested in `tests/EligibilityApi.Tests`.

## Run

```bash
dotnet run --project src/EligibilityApi
# Swagger UI: http://localhost:5000/swagger
# Health:     http://localhost:5000/health
```

EF Core uses the **InMemory provider** so the sample runs anywhere with no
database setup. The equivalent SQL Server schema and stored procedures are
in [`db/`](db/); switching to SQL Server is a one-line change
(`UseInMemoryDatabase` → `UseSqlServer(connectionString)`) plus the
`Microsoft.EntityFrameworkCore.SqlServer` package.

## Endpoints

| Method | Route | Description |
|---|---|---|
| GET | `/api/cases?status=&program=` | List cases, optional filters |
| GET | `/api/cases/{id}` | Get one case (404 ProblemDetails if missing) |
| POST | `/api/cases` | Create a case (validated DTO, 201 + Location) |
| PATCH | `/api/cases/{id}/status` | Caseworker decision: Pending / Approved / Denied / UnderReview |
| DELETE | `/api/cases/{id}` | Delete a case |
| GET | `/health` | Health check |

Each case response includes `likelyEligible` and `eligibilityReason` from
`Services/EligibilityRulesService.cs` — simplified household-size income-limit
rules kept free of database/I/O dependencies so they are directly unit
testable.

```bash
curl -X POST http://localhost:5000/api/cases \
  -H "Content-Type: application/json" \
  -d '{"applicantName":"Sample Applicant","programCode":"SNAP","householdSize":4,"monthlyIncome":2100}'
```
