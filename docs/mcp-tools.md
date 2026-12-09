# MCP tools

The official `ModelContextProtocol.AspNetCore` SDK exposes Streamable HTTP
servers. Each capability/scenario is a separate endpoint:

| Capability | IT Service Desk | CRM & Sales | Project Management |
|---|---|---|---|
| READONLY | `/mcp/readonly/itsm` | `/mcp/readonly/crm` | `/mcp/readonly/projects` |
| READWRITE | `/mcp/readwrite/itsm` | `/mcp/readwrite/crm` | `/mcp/readwrite/projects` |

The frontend's **MCP connection** card shows a copyable absolute URL. It
defaults to READONLY for the active scenario; in **MCP Editor**, it follows
the selected capability. In Azure, this URL uses the frontend's
`/api/mcp/...` proxy and requires an Entra API bearer token, except for
anonymous READONLY access described below.

## Anonymous READONLY access

When the [anonymous sample-data setting](deployment.md)
(`anonymousConnectionEnabled`) is on, a request with no `Authorization` header
to `/mcp/readonly/{scenario}` is served as the `Anonymous visitor` principal
with the `AnonymousReader` role. That pipeline reads the isolated anonymous
sample store, so it never sees changes made by signed-in users. Anonymous
calls are recorded in MCP activity. READWRITE endpoints, and any request with
an invalid `Authorization` header, still return `401`. With the setting off,
READONLY endpoints also return `401`.

## Authorization metadata and Origin checks

Outside demo mode, a `401` from an MCP endpoint carries
`WWW-Authenticate: Bearer resource_metadata="<public base>/.well-known/oauth-protected-resource/mcp/<capability>/<scenario>"`.
That anonymous, `no-store` endpoint (and the bare
`/.well-known/oauth-protected-resource`) returns RFC 9728 metadata:
`resource` (public MCP URL), `authorization_servers` (`NOVALABMCP_AUTHORITY`),
`scopes_supported` (`NOVALABMCP_SCOPE` when configured, otherwise empty),
`bearer_methods_supported: ["header"]`, and `resource_name`. In Development
demo mode there is no authorization server, so these routes return `404`.

The public base URL uses `X-Forwarded-Proto` (`http`/`https` only),
`X-Forwarded-Host` (valid `host[:port]` only), and `X-Forwarded-Prefix`
(path segments only), falling back to the request's own scheme and host. The
frontend proxy sends `X-Forwarded-Prefix: /api`.

To prevent DNS rebinding, MCP requests that send an `Origin` header are
rejected with `403` unless the origin is `NOVALABMCP_FRONTEND_ORIGIN` or is
listed in the optional comma-separated `NOVALABMCP_MCP_ALLOWED_ORIGINS`.
Origins are never derived from the request's `Host`. Requests without
`Origin` (CLI and server-side MCP clients) are allowed.

## Server metadata and tool annotations

Each endpoint reports `serverInfo` (for example `NovaLabMCP ITSM READONLY`,
version, and title) and endpoint-specific `instructions` on `initialize`.
Every tool declares a `title`, parameter descriptions, and annotations:
READONLY tools are `readOnlyHint: true, idempotentHint: true`; create/add/log
tools are non-destructive and non-idempotent; update/assign tools and
close/delete tools are `destructiveHint: true`. All tools set
`openWorldHint: false`.

`GET /api/v1/mcp/operations/{scenario}` returns the registered tools for a
scenario (READONLY first), sourced from the same SDK tool objects as
`tools/list`: `name`, `title`, `description`, `capability`, `endpoint`,
`method` (`tools/call`), the exact `inputSchema`, and `annotations`. It uses
the same access rules as record reads.

`tools/list` returns only the registered catalog for that endpoint. Names are
prefixed `readonly_itsm_`/`readwrite_itsm_`,
`readonly_crm_`/`readwrite_crm_`, or
`readonly_pm_`/`readwrite_pm_`. The REST catalog routes expose the corresponding
tool names for the UI and client setup.

## Representative tools

- ITSM: `readonly_itsm_list_tickets`, `readonly_itsm_get_dashboard`,
  `readwrite_itsm_create_ticket`, `readwrite_itsm_assign_ticket`,
  `readwrite_itsm_resolve_ticket`, `readwrite_itsm_close_ticket`.
- CRM: `readonly_crm_list_accounts`, `readonly_crm_get_pipeline_summary`,
  `readwrite_crm_create_lead`, `readwrite_crm_qualify_lead`,
  `readwrite_crm_update_opportunity`.
- Projects: `readonly_pm_list_projects`, `readonly_pm_get_project_health`,
  `readwrite_pm_create_task`, `readwrite_pm_assign_task`,
  `readwrite_pm_complete_task`, `readwrite_pm_add_status_update`.

Each tool validates its bounded input through the shared store. List tools
(`list_*` and `search_knowledge`) accept `page`, `pageSize` (1-50), `query`,
`sort`, `order` (`asc` or `desc`), `filterBy`, and `filter`. Write tools
require `DemoEditor` or `DemoAdmin`; read tools require `DemoViewer` or higher
(or the anonymous reader described above).
The role is derived from the authenticated principal, not an MCP argument.
Local Development may set `X-Demo-Role`; production ignores demo headers and
requires a bearer token with the configured Entra audience and role claim.
High-impact operations require an explicit `confirm` argument.

Validation, not-found, conflict, and authorization failures are returned as a
`CallToolResult` with `isError: true` and a safe message the model can act on,
for example `An error occurred invoking 'readonly_itsm_list_tickets': order
must be "asc" or "desc".` Missing required arguments are reported the same
way. Unknown tools and malformed JSON-RPC requests return JSON-RPC errors.

Every recorded activity event includes `url`, the public URL of the MCP
endpoint that was called (without query string, at most 300 characters).

READONLY endpoints also expose a domain glossary through `resources/list` and
`resources/read`, plus three analysis prompts through `prompts/list` and
`prompts/get`:

- ITSM: `novalabmcp://itsm/glossary`, `daily_incident_review`,
  `analyze_major_incident`, `team_workload_summary`.
- CRM: `novalabmcp://crm/glossary`, `weekly_pipeline_review`,
  `opportunity_risk_review`, `prepare_account_briefing`.
- Projects: `novalabmcp://projects/glossary`, `portfolio_health_review`,
  `project_risk_assessment`, `weekly_status_report`.

Prompts direct clients to use READONLY tools for investigation; they do not
authorize or perform mutations. READWRITE endpoints do not register resources
or prompts.

## Local test

Start the API in Development, then list the ITSM read-only tools:

```bash
curl -sS http://localhost:5290/mcp/readonly/itsm \
  -H 'Content-Type: application/json' \
  -H 'Accept: application/json, text/event-stream' \
  -d '{"jsonrpc":"2.0","id":1,"method":"tools/list","params":{}}'
```

Invoke a tool:

```bash
curl -sS http://localhost:5290/mcp/readonly/itsm \
  -H 'Content-Type: application/json' \
  -H 'Accept: application/json, text/event-stream' \
  -d '{"jsonrpc":"2.0","id":2,"method":"tools/call","params":{"name":"readonly_itsm_list_tickets","arguments":{"page":1,"pageSize":10}}}'
```

Run `bash tests/smoke-test.sh` to verify REST seed data, all six catalogs,
read-only calls, tool annotations, sorting, authorized writes, a denied write,
and activity capture with URLs across all three domains. After a Release build,
`bash tests/anonymous-read-smoke.sh` checks the production-mode anonymous REST
and READONLY MCP boundaries, masking, metadata, and Origin rules.
