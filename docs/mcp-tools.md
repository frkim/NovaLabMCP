# MCP tools

The official `ModelContextProtocol.AspNetCore` SDK exposes Streamable HTTP
servers. Each capability/scenario is a separate endpoint:

| Scenario | READ | WRITE |
|---|---|---|
| IT Service Desk | `/mcp/read/itsm` | `/mcp/write/itsm` |
| CRM & Sales | `/mcp/read/crm` | `/mcp/write/crm` |
| Project Management | `/mcp/read/projects` | `/mcp/write/projects` |
| HR & Leave Management | `/mcp/read/hr` | `/mcp/write/hr` |
| Procurement & Inventory | `/mcp/read/procurement` | `/mcp/write/procurement` |

The frontend's **MCP connection** card shows a copyable absolute URL. It
defaults to READ for the active scenario; in **MCP Editor**, it follows
the selected capability. In Azure, this URL uses the frontend's
`/api/mcp/...` proxy and requires an Entra API bearer token, except for
anonymous READ access described below.

## Anonymous READ access

When the [anonymous sample-data setting](deployment.md)
(`anonymousConnectionEnabled`) is on, a request with no `Authorization` header
to `/mcp/read/{scenario}` is served as the `Anonymous visitor` principal
with the `AnonymousReader` role. That pipeline reads the isolated anonymous
sample store, so it never sees changes made by signed-in users. Anonymous
calls are recorded in MCP activity. WRITE endpoints, and any request with
an invalid `Authorization` header, still return `401`. With the setting off,
READ endpoints also return `401`.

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

Each endpoint reports `serverInfo` (for example `NovaLabMCP ITSM READ`,
version, and title) and endpoint-specific `instructions` on `initialize`.
Every tool declares a `title`, parameter descriptions, and annotations:
READ tools are `readOnlyHint: true, idempotentHint: true`; create/add/log
tools are non-destructive and non-idempotent; update/assign tools and
close/delete tools are `destructiveHint: true`. All tools set
`openWorldHint: false`.

`GET /api/v1/mcp/operations/{scenario}` returns the registered tools for a
scenario (READ first), sourced from the same SDK tool objects as
`tools/list`: `name`, `title`, `description`, `capability`, `endpoint`,
`method` (`tools/call`), the exact `inputSchema`, and `annotations`. It uses
the same access rules as record reads.

`tools/list` returns only the registered catalog for that endpoint. Names are
prefixed `read_itsm_`/`write_itsm_`,
`read_crm_`/`write_crm_`, `read_pm_`/`write_pm_`,
`read_hr_`/`write_hr_`, or `read_procurement_`/`write_procurement_`.
The REST catalog routes expose the corresponding
tool names for the UI and client setup.

## Representative tools

- ITSM: `read_itsm_list_tickets`, `read_itsm_get_dashboard`,
  `write_itsm_create_ticket`, `write_itsm_assign_ticket`,
  `write_itsm_resolve_ticket`, `write_itsm_close_ticket`.
- CRM: `read_crm_list_accounts`, `read_crm_get_pipeline_summary`,
  `write_crm_create_lead`, `write_crm_qualify_lead`,
  `write_crm_update_opportunity`.
- Projects: `read_pm_list_projects`, `read_pm_get_project_health`,
  `write_pm_create_task`, `write_pm_assign_task`,
  `write_pm_complete_task`, `write_pm_add_status_update`.
- HR: `read_hr_list_departments`, `read_hr_list_employees`,
  `read_hr_list_leave_requests`, `read_hr_get_leave_request`,
  `write_hr_create_leave_request`, `write_hr_update_leave_request`,
  `write_hr_delete_leave_request`.
- Procurement: `read_procurement_list_suppliers`,
  `read_procurement_list_inventory`, `read_procurement_list_purchase_orders`,
  `read_procurement_get_purchase_order`, `write_procurement_create_purchase_order`,
  `write_procurement_update_purchase_order`, `write_procurement_delete_purchase_order`.

The MCP Editor includes seeded examples for requesting and approving leave and
creating and submitting purchase orders. Create payloads use `request` for HR
and `order` for procurement. Updates use `id` and `changes`; deletes require
`id` and `confirm: true`. Parent collections can be managed through REST/UI.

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
for example `An error occurred invoking 'read_itsm_list_tickets': order
must be "asc" or "desc".` Missing required arguments are reported the same
way. Unknown tools and malformed JSON-RPC requests return JSON-RPC errors.

Every recorded activity event includes `url`, the public URL of the MCP
endpoint that was called (without query string, at most 300 characters).

READ endpoints also expose a domain glossary through `resources/list` and
`resources/read`, plus three analysis prompts through `prompts/list` and
`prompts/get`:

- ITSM: `novalabmcp://itsm/glossary`, `daily_incident_review`,
  `analyze_major_incident`, `team_workload_summary`.
- CRM: `novalabmcp://crm/glossary`, `weekly_pipeline_review`,
  `opportunity_risk_review`, `prepare_account_briefing`.
- Projects: `novalabmcp://projects/glossary`, `portfolio_health_review`,
  `project_risk_assessment`, `weekly_status_report`.
- HR: `novalabmcp://hr/glossary`, `hr_leave_review`,
  `hr_department_coverage_review`, `hr_leave_request_review`.
- Procurement: `novalabmcp://procurement/glossary`,
  `procurement_replenishment_review`, `procurement_supplier_review`,
  `procurement_purchase_order_review`.

Prompts direct clients to use READ tools for investigation; they do not
authorize or perform mutations. WRITE endpoints do not register resources
or prompts.

## Local test

Start the API in Development, then list the ITSM read-only tools:

```bash
curl -sS http://localhost:5290/mcp/read/itsm \
  -H 'Content-Type: application/json' \
  -H 'Accept: application/json, text/event-stream' \
  -d '{"jsonrpc":"2.0","id":1,"method":"tools/list","params":{}}'
```

Invoke a tool:

```bash
curl -sS http://localhost:5290/mcp/read/itsm \
  -H 'Content-Type: application/json' \
  -H 'Accept: application/json, text/event-stream' \
  -d '{"jsonrpc":"2.0","id":2,"method":"tools/call","params":{"name":"read_itsm_list_tickets","arguments":{"page":1,"pageSize":10}}}'
```

Run `bash tests/smoke-test.sh` to verify REST seed data, all ten catalogs,
read-only calls, tool annotations, sorting, authorized writes, a denied write,
and activity capture with URLs across all five domains. After a Release build,
`bash tests/anonymous-read-smoke.sh` checks the production-mode anonymous REST
and READ MCP boundaries, masking, metadata, and Origin rules.
