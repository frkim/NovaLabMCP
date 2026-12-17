# NovaLabMCP

NovaLabMCP is an in-memory enterprise systems simulator demonstrating isolated
IT Service Desk, CRM & Sales, Project Management, HR & Leave Management, and
Procurement & Inventory scenarios through a .NET
10 REST API and separate read-only/read-write MCP Streamable HTTP endpoints.
The Next.js application provides a scenario data explorer and a live MCP
Command Center.

![NovaLabMCP scenario explorer](docs/images/novalabmcp-ui.png)

> **Demo data only:** data and MCP activity are held in process memory and reset
> when the API restarts. Do not use real customer data or treat the service as a
> production business system.

## Prerequisites

- .NET 10 SDK
- Node.js 24 and npm

## Run locally

Start the API (development settings enable local demo authentication):

```bash
dotnet restore NovaLabMCP.sln
dotnet run --project src/NovaLabMCP.Api
```

The launch profile listens on `http://localhost:5290`. In another terminal:

```bash
cd src/novalabmcp-web
npm ci
NEXT_PUBLIC_API_URL=http://localhost:5290 npm run dev
```

Open <http://localhost:3000>. The role selector is a local-only demo control;
the API accepts `X-Demo-Role: DemoViewer`, `DemoEditor`, or `DemoAdmin` only in
Development. Demo authentication is rejected outside Development. Production
mode requires `NOVALABMCP_AUTHORITY` and `NOVALABMCP_AUDIENCE` and validates
Entra-issued bearer tokens.

Useful checks:

```bash
dotnet build NovaLabMCP.sln
dotnet test NovaLabMCP.sln
cd src/novalabmcp-web
npm run lint
npm run typecheck
npm run build
npm audit
```

## REST and MCP

- REST base path: `/api/v1/{itsm|crm|projects|hr|procurement}/{entity}`
- OpenAPI: `/openapi/v1.json`
- Health: `/health/live` and `/health/ready`
- MCP tools: `/mcp/{read|write}/{itsm|crm|projects|hr|procurement}`
- MCP operations (tool schemas and annotations): `/api/v1/mcp/operations/{scenario}`
- MCP activity: `/api/v1/mcp-activity` (`DELETE` clears it for `DemoAdmin`) and
  `/api/v1/mcp-activity/stream`
- MCP OAuth protected resource metadata:
  `/.well-known/oauth-protected-resource/mcp/{capability}/{scenario}`

Each MCP path has an independent tool catalog. For example, a local MCP client
can connect to the IT Service Desk read-only endpoint:

```json
{
  "servers": {
    "novalabmcp-itsm-read": {
      "type": "http",
      "url": "http://localhost:5290/mcp/read/itsm"
    }
  }
}
```

Use `/mcp/write/itsm`, `/mcp/read/crm`,
`/mcp/write/crm`, `/mcp/read/projects`, or
`/mcp/write/projects`, `/mcp/{read|write}/hr`, or
`/mcp/{read|write}/procurement` for other capabilities. In local development, set
`X-Demo-Role: DemoEditor` in the MCP client's HTTP headers to exercise write
tools. Never send demo-role headers to production; deployed requests use
bearer-token authentication and server-side role claims.

Example read-only MCP tool call:

```bash
curl -sS http://localhost:5290/mcp/read/itsm \
  -H 'Content-Type: application/json' \
  -H 'Accept: application/json, text/event-stream' \
  -d '{"jsonrpc":"2.0","id":1,"method":"tools/call","params":{"name":"read_itsm_list_tickets","arguments":{"page":1,"pageSize":10}}}'
```

Activity is redacted, bounded, and ephemeral. Editors and admins see full
events; viewers and anonymous visitors (when anonymous reads are enabled) see
masked callers. When anonymous reads are enabled, unauthenticated clients can
also use the READ MCP endpoints against the isolated sample data. REST/UI
mutations are not reported as MCP commands.

## Business scenarios

| Scenario | Sample data and demo flow |
|---|---|
| IT Service Desk | Investigate incidents, assign support, and resolve tickets. |
| CRM & Sales | Review accounts and pipeline, qualify leads, and log activities. |
| Project Management | Track projects, task dependencies, milestones, and delivery risks. |
| HR & Leave Management | Browse departments and employees, review pending leave, and create or approve requests. |
| Procurement & Inventory | Review suppliers and stock levels, then create and submit replenishment orders. |

HR uses its own employees, separate from service desk employees. Leave requests
require an active HR employee and an ordered date range. Purchase orders require
an existing supplier and inventory item, a positive whole quantity, and a
non-negative unit price. Deleting related parent records is blocked.
Order status changes are simulated; receiving an order does not automatically
change stock levels. Use the REST inventory editor to adjust demo quantities.

## Repository map

- `src/NovaLabMCP.Api` — REST API, in-memory scenario store, MCP tools, and
  activity streaming.
- `src/novalabmcp-web` — Next.js/TypeScript/MUI frontend.
- `tests/NovaLabMCP.Tests` — domain store and MCP capability tests.
- `docs` — architecture, MCP usage, deployment, and UI screenshot.
- `NovaLabMCP-implementation-spec.md` — full implementation requirements.

## Deployment

Dependency installs use approved package sources. See the
[package-feed standard](https://github.com/frkim/ai-coding-standards/blob/main/standards/development/package-feeds.md).

Azure Container Apps infrastructure is deployed through GitHub Actions using
the `AZURE_CREDENTIALS` environment secret. See
[deployment instructions](docs/deployment.md) for the required Azure/GitHub
configuration and deployment limitations.
