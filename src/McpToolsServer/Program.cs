using System.Text.Json;
using System.Text.Json.Nodes;

// McpToolsServer — a small Model Context Protocol (MCP) style server.
//
// Transport: newline-delimited JSON-RPC 2.0 over stdio, which is how local
// MCP servers are launched by MCP clients (the client starts the process
// and speaks JSON-RPC on stdin/stdout). Implemented methods:
//   initialize, notifications/initialized, ping, tools/list, tools/call
//
// IMPORTANT for stdio servers: stdout is the protocol channel — never log
// to stdout. Diagnostics go to stderr.

var tools = new EligibilityTools();

string? line;
while ((line = Console.ReadLine()) is not null)
{
    if (string.IsNullOrWhiteSpace(line))
        continue;

    JsonNode? request;
    try
    {
        request = JsonNode.Parse(line);
    }
    catch (JsonException ex)
    {
        WriteError(null, -32700, $"Parse error: {ex.Message}");
        continue;
    }

    var method = request?["method"]?.GetValue<string>();
    var id = request?["id"]?.DeepClone(); // null for notifications
    var parameters = request?["params"] as JsonObject;

    try
    {
        switch (method)
        {
            case "initialize":
                WriteResult(id, new JsonObject
                {
                    ["protocolVersion"] =
                        parameters?["protocolVersion"]?.GetValue<string>() ?? "2024-11-05",
                    ["capabilities"] = new JsonObject { ["tools"] = new JsonObject() },
                    ["serverInfo"] = new JsonObject
                    {
                        ["name"] = "eligibility-tools",
                        ["version"] = "1.0.0",
                    },
                });
                break;

            case "notifications/initialized":
                // Notification: no response.
                break;

            case "ping":
                WriteResult(id, new JsonObject());
                break;

            case "tools/list":
                WriteResult(id, new JsonObject { ["tools"] = tools.ListTools() });
                break;

            case "tools/call":
                WriteResult(id, tools.CallTool(parameters));
                break;

            default:
                if (id is not null)
                    WriteError(id, -32601, $"Method not found: {method}");
                break;
        }
    }
    catch (Exception ex)
    {
        Console.Error.WriteLine($"Error handling '{method}': {ex.Message}");
        if (id is not null)
            WriteError(id, -32603, $"Internal error: {ex.Message}");
    }
}

static void WriteResult(JsonNode? id, JsonObject result) =>
    Console.WriteLine(new JsonObject
    {
        ["jsonrpc"] = "2.0",
        ["id"] = id,
        ["result"] = result,
    }.ToJsonString());

static void WriteError(JsonNode? id, int code, string message) =>
    Console.WriteLine(new JsonObject
    {
        ["jsonrpc"] = "2.0",
        ["id"] = id,
        ["error"] = new JsonObject { ["code"] = code, ["message"] = message },
    }.ToJsonString());

/// <summary>Eligibility tools exposed over MCP. Sample data only.</summary>
internal sealed class EligibilityTools
{
    // Monthly income limit for a household of 1 (sample figures, kept in
    // sync with EligibilityApi's EligibilityRulesService).
    private static readonly Dictionary<string, decimal> BaseLimits =
        new(StringComparer.OrdinalIgnoreCase)
        {
            ["SNAP"] = 1580m,
            ["Medicaid"] = 1732m,
            ["TANF"] = 900m,
            ["CHIP"] = 2600m,
        };

    private const decimal PerAdditionalMember = 550m;

    // Fictional sample case counts by program/status.
    private static readonly (string Program, string Status, int Count)[] SampleCases =
    {
        ("SNAP", "Approved", 42), ("SNAP", "Pending", 13), ("SNAP", "Denied", 7),
        ("Medicaid", "Approved", 58), ("Medicaid", "UnderReview", 9),
        ("TANF", "Pending", 6), ("CHIP", "Approved", 31), ("CHIP", "Denied", 4),
    };

    public JsonArray ListTools() => new()
    {
        Tool("eligibility_rule_lookup",
            "Check likely eligibility for a program given household size and monthly income.",
            new JsonObject
            {
                ["type"] = "object",
                ["properties"] = new JsonObject
                {
                    ["programCode"] = Prop("string", "Program code: SNAP, Medicaid, TANF, or CHIP."),
                    ["householdSize"] = Prop("integer", "Number of people in the household (1-20)."),
                    ["monthlyIncome"] = Prop("number", "Monthly household income in US dollars."),
                },
                ["required"] = new JsonArray { "programCode", "householdSize", "monthlyIncome" },
            }),
        Tool("income_limit_lookup",
            "Get the monthly income limit for a program and household size.",
            new JsonObject
            {
                ["type"] = "object",
                ["properties"] = new JsonObject
                {
                    ["programCode"] = Prop("string", "Program code: SNAP, Medicaid, TANF, or CHIP."),
                    ["householdSize"] = Prop("integer", "Number of people in the household (1-20)."),
                },
                ["required"] = new JsonArray { "programCode", "householdSize" },
            }),
        Tool("case_status_summary",
            "Summarize sample eligibility case counts by program and status.",
            new JsonObject
            {
                ["type"] = "object",
                ["properties"] = new JsonObject
                {
                    ["programCode"] = Prop("string", "Optional program code filter."),
                },
            }),
    };

    public JsonObject CallTool(JsonObject? parameters)
    {
        var name = parameters?["name"]?.GetValue<string>() ?? string.Empty;
        var args = parameters?["arguments"] as JsonObject ?? new JsonObject();

        try
        {
            var text = name switch
            {
                "eligibility_rule_lookup" => EligibilityLookup(args),
                "income_limit_lookup" => IncomeLimitLookup(args),
                "case_status_summary" => CaseStatusSummary(args),
                _ => throw new ArgumentException($"Unknown tool '{name}'."),
            };
            return TextResult(text, isError: false);
        }
        catch (ArgumentException ex)
        {
            // Tool-level errors are reported in the result with isError=true,
            // so the calling model can see and correct them.
            return TextResult(ex.Message, isError: true);
        }
    }

    private static string EligibilityLookup(JsonObject args)
    {
        var (program, household) = ReadProgramAndHousehold(args);
        var income = args["monthlyIncome"]?.GetValue<decimal>()
            ?? throw new ArgumentException("monthlyIncome is required.");
        if (income < 0)
            throw new ArgumentException("monthlyIncome cannot be negative.");

        var limit = IncomeLimit(program, household);
        var eligible = income <= limit;
        return JsonSerializer.Serialize(new
        {
            programCode = program,
            householdSize = household,
            monthlyIncome = income,
            incomeLimit = limit,
            likelyEligible = eligible,
            reason = eligible
                ? $"Income {income:C0} is at or below the {program} limit of {limit:C0} for a household of {household}."
                : $"Income {income:C0} exceeds the {program} limit of {limit:C0} for a household of {household}.",
        });
    }

    private static string IncomeLimitLookup(JsonObject args)
    {
        var (program, household) = ReadProgramAndHousehold(args);
        return JsonSerializer.Serialize(new
        {
            programCode = program,
            householdSize = household,
            monthlyIncomeLimit = IncomeLimit(program, household),
        });
    }

    private static string CaseStatusSummary(JsonObject args)
    {
        var filter = args["programCode"]?.GetValue<string>();
        var rows = SampleCases
            .Where(r => string.IsNullOrWhiteSpace(filter) ||
                        string.Equals(r.Program, filter, StringComparison.OrdinalIgnoreCase))
            .Select(r => new { program = r.Program, status = r.Status, caseCount = r.Count })
            .ToList();
        if (rows.Count == 0)
            throw new ArgumentException(
                $"No sample cases for program '{filter}'. Known programs: {string.Join(", ", BaseLimits.Keys)}.");

        return JsonSerializer.Serialize(new
        {
            totalCases = rows.Sum(r => r.caseCount),
            byProgramStatus = rows,
        });
    }

    private static (string Program, int Household) ReadProgramAndHousehold(JsonObject args)
    {
        var program = args["programCode"]?.GetValue<string>()?.Trim()
            ?? throw new ArgumentException("programCode is required.");
        if (!BaseLimits.ContainsKey(program))
            throw new ArgumentException(
                $"Unknown program code '{program}'. Known programs: {string.Join(", ", BaseLimits.Keys)}.");

        var household = args["householdSize"]?.GetValue<int>()
            ?? throw new ArgumentException("householdSize is required.");
        if (household is < 1 or > 20)
            throw new ArgumentException("householdSize must be between 1 and 20.");

        // Return the canonical casing of the program code.
        var canonical = BaseLimits.Keys.First(
            k => string.Equals(k, program, StringComparison.OrdinalIgnoreCase));
        return (canonical, household);
    }

    private static decimal IncomeLimit(string program, int household) =>
        BaseLimits[program] + (household - 1) * PerAdditionalMember;

    private static JsonObject Tool(string name, string description, JsonObject inputSchema) =>
        new()
        {
            ["name"] = name,
            ["description"] = description,
            ["inputSchema"] = inputSchema,
        };

    private static JsonObject Prop(string type, string description) =>
        new() { ["type"] = type, ["description"] = description };

    private static JsonObject TextResult(string text, bool isError) => new()
    {
        ["content"] = new JsonArray
        {
            new JsonObject { ["type"] = "text", ["text"] = text },
        },
        ["isError"] = isError,
    };
}
