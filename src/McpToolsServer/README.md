# McpToolsServer

A small **Model Context Protocol (MCP)** style server in .NET 8 (portfolio
sample, fictional data).

MCP is an open protocol that lets AI applications (clients) discover and
call tools exposed by servers. A local MCP server is typically launched by
the client as a subprocess and speaks **JSON-RPC 2.0 over stdio** —
newline-delimited JSON on stdin/stdout. This sample implements that core
directly (no SDK dependency) so the protocol handling is easy to review:

- `initialize` — protocol version + capabilities + server info handshake
- `notifications/initialized` — accepted, no response (it is a notification)
- `ping`
- `tools/list` — tool names, descriptions, and JSON-Schema `inputSchema`s
- `tools/call` — dispatch by tool name; tool-level errors return
  `isError: true` content so the calling model can correct its arguments;
  unknown methods return JSON-RPC error `-32601`

> Stdio rule demonstrated in the code: stdout is the protocol channel, so
> diagnostics go to stderr only.

## Tools

| Tool | Arguments | Returns |
|---|---|---|
| `eligibility_rule_lookup` | `programCode`, `householdSize`, `monthlyIncome` | Likely-eligible flag, income limit, reason |
| `income_limit_lookup` | `programCode`, `householdSize` | Monthly income limit |
| `case_status_summary` | optional `programCode` | Sample case counts by program/status |

## Try it manually

```bash
dotnet run --project src/McpToolsServer
```

Then paste one JSON-RPC message per line:

```json
{"jsonrpc":"2.0","id":1,"method":"initialize","params":{"protocolVersion":"2024-11-05","capabilities":{},"clientInfo":{"name":"manual-test","version":"1.0"}}}
{"jsonrpc":"2.0","method":"notifications/initialized"}
{"jsonrpc":"2.0","id":2,"method":"tools/list"}
{"jsonrpc":"2.0","id":3,"method":"tools/call","params":{"name":"eligibility_rule_lookup","arguments":{"programCode":"SNAP","householdSize":4,"monthlyIncome":2100}}}
```

In production I would build on the official MCP C# SDK and add resources/
prompts, structured logging to stderr, and configuration via environment
variables; the tool definitions and domain logic would stay the same.
