# Azure Container Apps deployment

The deployment uses the existing `AZURE_CREDENTIALS` GitHub Actions secret to
sign in to Azure. If the Azure resources and Entra registrations already
exist, skip to [Deploy and verify](#deploy-and-verify). Otherwise, complete
the one-time setup in a dedicated resource group.

## What is provisioned

`infra/bicep/main.bicep` creates a Basic Azure Container Registry, two
user-assigned identities with registry `AcrPull`, a Container Apps environment,
and a Log Analytics workspace. The workflow deploys API and frontend images
by immutable digest via `infra/bicep/apps.bicep`, which references the
bootstrapped resources without rewriting their role assignments.

Both apps use HTTPS ingress and a single active revision, with minimum and
maximum replicas set to one. The API has `/health/live` and `/health/ready`
probes; the web app probes `/`. The backend validates Entra bearer tokens,
requires demo auth to be disabled, and binds the frontend CORS allowlist to an
explicit origin. The frontend server proxies same-origin `/api/*` requests to
the API and forwards the authenticated request; the browser is not given an
internal app hostname. There is no business-data persistence or high
availability: deployments and restarts reset in-memory records and activity.

## One-time bootstrap

1. Use a dedicated resource group and the service principal configured in
   `AZURE_CREDENTIALS`. If the secret already works at repository scope,
   there is no need to recreate it. Do not commit or print the credential.
   The JSON must contain `clientId`, `clientSecret`, `subscriptionId`, and
   `tenantId`. The deployment identity
   needs Contributor on only the dedicated resource group and `AcrPush` on
   the created registry. An administrator performing bootstrap needs
   permission to create managed identities and role assignments. Do not
   grant the workflow identity subscription-wide Owner.
2. Bootstrap the registry and runtime environment, with no image reference:

   ```bash
   az deployment group create \
     --resource-group "$AZURE_RESOURCE_GROUP" \
     --template-file infra/bicep/main.bicep \
     --parameters \
       environmentName="$NOVALABMCP_ENVIRONMENT_NAME" \
       registryName="$NOVALABMCP_REGISTRY_NAME" \
      --query properties.outputs --output json
   ```

3. Allow the two app managed identities' `AcrPull` assignments to propagate
   before the first app deployment. The GitHub identity also needs `AcrPush`
   on the registry.
4. Create single-tenant Entra app registrations for the API and SPA in the
   deployment identity's tenant. Configure the API to issue v2 access tokens
   (`api.requestedAccessTokenVersion` set to `2`), expose a delegated scope,
   and add that permission to the SPA registration. Register the bootstrap
   output `webUrl` as the SPA redirect URI. Define `DemoViewer`, `DemoEditor`,
   and `DemoAdmin` on the API registration and assign user roles as needed.
   Allow `DemoViewer` for both users and applications, and assign that app
   role to the deployment service principal for the smoke test.
5. Configure reviewers or deployment branch restrictions on the `production`
   GitHub environment as appropriate. Store deployment settings under
   **Settings > Environments > production > Environment variables**.
   The workflow reads these values directly; its dispatch dialog only exposes
   the deployment checkbox and GitHub's branch selector.

   | Environment variable | Value |
   | --- | --- |
   | `AZURE_RESOURCE_GROUP` | Resource group used for bootstrap |
   | `NOVALABMCP_ENVIRONMENT_NAME` | Bootstrap resource prefix |
   | `NOVALABMCP_REGISTRY_NAME` | Bootstrapped registry name, without hostname suffix |
   | `ENTRA_CLIENT_ID` | SPA application (client) ID |
   | `ENTRA_API_AUDIENCE` | API application (client) ID |
   | `ENTRA_API_SCOPE` | Full delegated scope, e.g. `api://<api-client-id>/access_as_user` |
   | `NOVALABMCP_ALLOW_ANONYMOUS_READ` | `true` or `false`; defaults to `true` when unset |

   The workflow derives the tenant and authority from Azure sign-in and the
   frontend origin from the Container Apps environment. Keep credentials in
   GitHub Actions secrets, not variables.

## Deploy and verify

The `Validate and deploy` workflow runs on pull requests and pushes to `main`.
It restores/builds/tests .NET, lints/type-checks/audits/builds the frontend,
smoke-tests REST and MCP for each scenario, and validates Bicep. Pull requests
and non-deploying runs also build both images without Azure credentials.

Every push to `main` deploys automatically once validation passes; approve the
`production` environment if reviewers are configured. Release runs on `main`
are queued rather than cancelled, so an in-progress deployment always
finishes. To redeploy without a new commit, manually dispatch the workflow
from `main` with `deploy=true`. The deploy job checks
the settings, signs in with `AZURE_CREDENTIALS`, and verifies that the Azure
targets and smoke-test token are available before building. It publishes
commit-tagged images, resolves their ACR digests, and deploys the exact
digest references. The deployment builds the images once rather than
repeating the separate CI image build. After deployment it checks API and
frontend health, verifies the configured anonymous REST behavior, and uses the
deployment identity's token to check direct API access, seeded records through
the frontend proxy, and the read-only MCP tool catalog. It verifies anonymous
READONLY MCP through the frontend proxy (`200` when anonymous reads are on,
otherwise `401`) and that anonymous READWRITE MCP returns `401`. It also
verifies that the viewer identity receives masked MCP activity
(`masked: true`) and cannot clear it (`403`). The run summary
lists the frontend, API, and default read-only MCP URLs.

For browser access, assign each intended user the API's `DemoViewer` role
(or an explicitly appropriate higher role) on the API enterprise application.
Successful Entra sign-in alone does not grant access to records. After a role
change, retry the data load to refresh the token, or sign out and back in.

The API defaults to anonymous sample-data reads when
`NOVALABMCP_ALLOW_ANONYMOUS_READ` is unset; explicitly set it to `false` to
disable them. GitHub deployments and Bicep also default to `true`; set the
GitHub `production` environment variable to `false` to disable them on deployment.
Anonymous visitors can list and open only the original sample records, and can
use the READONLY MCP endpoints against that same isolated sample data. Their
view never includes changes made by signed-in users. Writes, resets, and
READWRITE MCP still require sign-in and their usual permissions.

### MCP Command Center access

| Caller | `GET /api/v1/mcp-activity`, `/{id}`, `/stream` | `DELETE /api/v1/mcp-activity` |
| --- | --- | --- |
| `DemoEditor`, `DemoAdmin` | Full events (`masked: false`) | `DemoAdmin` only (`204`) |
| `DemoViewer` | Masked events (`masked: true`) | `403` |
| Anonymous, setting on | Masked events (`masked: true`) | `401` |
| Anonymous, setting off | `401` | `401` |

Masking replaces `caller` with `Hidden` unless it is `Anonymous visitor`.
Signed-in callers without any demo role receive `403`.

The optional `NOVALABMCP_SCOPE` setting (Bicep `authScope`, set from
`ENTRA_API_SCOPE` by the workflow) is advertised as `scopes_supported` in the
MCP OAuth protected resource metadata; see [MCP tools](mcp-tools.md).

`GET /api/v1/settings` publicly returns `anonymousConnectionEnabled` and
`defaultTheme` (`system`, `light`, or `dark`). A caller with the existing
`DemoAdmin` role can `PATCH /api/v1/settings` with either or both properties.
Updates are atomic but process-local: they are lost on restart and not shared
between replicas. They do not update deployment configuration. The API does
not provision users: Entra identities
and role assignments, including administrator accounts, remain managed in
Entra; no local user CRUD or password authentication is provided.

The smoke check requires the deployment principal to be assigned the API's
`DemoViewer` app role. Authentication configuration must be valid; deployment
is considered failed if any health or access check fails. Do not deploy from an
untrusted pull request. Never pass access tokens through workflow outputs or
print them in logs.

## Operations, costs, and teardown

- Configure Entra tenant, API audience, exposed scope, SPA redirect URI, and
  app-role assignments before deployment. CORS is not authentication.
- A single replica and single active revision avoid concurrent independent
  in-memory state, at the cost of downtime during rollouts and no availability
  guarantee.
- The Basic ACR, one-replica Container Apps, Container Apps environment, and
  Log Analytics ingestion incur Azure charges. Review current regional pricing
  and set Log Analytics budget/retention controls before enabling public use.
- Logs and demo records are not durable audit or business records.
- To tear down, first confirm the resource group name and that it contains only
  this demo. Then run `az group delete --name "$AZURE_RESOURCE_GROUP"` and
  confirm the interactive prompt. This deletes every resource in that group;
  never select a shared or unrelated resource group.
