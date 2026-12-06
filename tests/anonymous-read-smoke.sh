#!/usr/bin/env bash
set -euo pipefail

cd "$(dirname "${BASH_SOURCE[0]}")/../src/NovaLabMCP.Api"
api_dll="bin/Release/net10.0/NovaLabMCP.Api.dll"
api_base="http://127.0.0.1:${ANONYMOUS_READ_SMOKE_PORT:-5291}"
api_pid=""

if [[ ! -f "$api_dll" ]]; then
  printf 'Build NovaLabMCP.Api in Release before running this smoke test.\n' >&2
  exit 1
fi

request() {
  curl --disable --noproxy '*' --silent --show-error --max-time 5 "$@"
}

stop_api() {
  if [[ -n "$api_pid" ]]; then
    kill "$api_pid" 2>/dev/null || true
    wait "$api_pid" 2>/dev/null || true
    api_pid=""
  fi
}
trap stop_api EXIT

start_api() {
  local setting="$1" environment="${2:-Production}" attempt
  if request --max-time 1 "${api_base}/health/live" >/dev/null 2>&1; then
    printf '%s is already in use; set ANONYMOUS_READ_SMOKE_PORT to a free port.\n' "$api_base" >&2
    return 1
  fi
  printf 'Starting Production API with NOVALABMCP_ALLOW_ANONYMOUS_READ=%s\n' "$setting"
  (
    export ASPNETCORE_ENVIRONMENT="$environment" DOTNET_ENVIRONMENT="$environment"
    if [[ "$environment" == Development ]]; then
      export NOVALABMCP_DEMO_AUTH_ENABLED=true
    else
      export NOVALABMCP_DEMO_AUTH_ENABLED=false
    fi
    export NOVALABMCP_AUTHORITY=https://127.0.0.1:1 NOVALABMCP_AUDIENCE=novalabmcp-smoke
    if [[ "$setting" == unset ]]; then
      unset NOVALABMCP_ALLOW_ANONYMOUS_READ
    else
      export NOVALABMCP_ALLOW_ANONYMOUS_READ="$setting"
    fi
    exec dotnet "$api_dll" --urls "$api_base"
  ) &
  api_pid=$!
  for ((attempt = 0; attempt < 30; attempt++)); do
    kill -0 "$api_pid" 2>/dev/null || break
    if request --fail --max-time 1 "${api_base}/health/live" >/dev/null 2>&1; then
      return 0
    fi
    sleep 1
  done
  printf 'Production API did not become ready at %s (setting: %s).\n' "$api_base" "$setting" >&2
  return 1
}

expect_status() {
  local expected="$1" method="$2" path="$3" response status
  shift 3
  if ! response="$(request --write-out $'\n%{http_code}' --request "$method" "$@" "${api_base}${path}")"; then
    printf 'Request failed: %s %s\n' "$method" "$path" >&2
    return 1
  fi
  status="${response##*$'\n'}"
  if [[ "$status" != "$expected" ]]; then
    printf 'Expected HTTP %s from %s %s; got %s (%s)\n' "$expected" "$method" "$path" "$status" "$*" >&2
    return 1
  fi
  if [[ "$expected" == 200 ]]; then
    printf '%s\n' "${response%$'\n'*}"
  fi
}

assert_json() {
  local message="$1"
  shift
  if ! jq -e "$@" >/dev/null; then
    printf '%s\n' "$message" >&2
    return 1
  fi
}

records=(
  'itsm|tickets|40|status|Resolved|INC-41000'
  'crm|accounts|25|industry|Financial Services|Northstar Components'
  'projects|projects|12|status|Planning|Global ERP Finance Rollout'
)

for setting in false; do
  start_api "$setting"
  for record in "${records[@]}"; do
    IFS='|' read -r scenario entity _ <<<"$record"
    expect_status 401 GET "/api/v1/${scenario}/${entity}"
    expect_status 401 GET "/api/v1/${scenario}/${entity}/${scenario}-${entity}-001"
  done
  stop_api
done

start_api unset
expect_status 200 GET /api/v1/settings |
  assert_json "Default settings are incorrect." \
    '.anonymousConnectionEnabled == true and .defaultTheme == "system"'
expect_status 200 GET /api/v1/itsm/tickets >/dev/null
expect_status 401 PATCH /api/v1/settings -H 'Content-Type: application/json' \
  -H 'X-Demo-Role: DemoAdmin' -d '{"anonymousConnectionEnabled":false}'
stop_api

start_api true
for record in "${records[@]}"; do
  IFS='|' read -r scenario entity total field value name <<<"$record"
  collection="/api/v1/${scenario}/${entity}"
  id="${scenario}-${entity}-001"
  page="$(expect_status 200 GET "${collection}?page=1&pageSize=1&sort=id")"
  assert_json "$collection did not return the expected seed page." \
    --arg id "$id" --arg name "$name" --argjson total "$total" \
    '.page == 1 and .pageSize == 1 and .totalCount == $total
     and (.items | length) == 1 and .items[0].id == $id and .items[0].name == $name' <<<"$page"
  expect_status 200 GET "${collection}/${id}" |
    assert_json "$collection/$id did not match the seed page." \
      --argjson seed "$(jq -c '.items[0]' <<<"$page")" '. == $seed'
  expect_status 200 GET "$collection" --get --data-urlencode "filterBy=$field" --data-urlencode "filter=$value" |
    assert_json "$collection did not apply the $field filter." \
      --arg field "$field" --arg value "$value" --argjson total "$total" \
      '.totalCount > 0 and .totalCount < $total
       and (.items | length) > 0 and all(.items[]; .[$field] == $value)'
  expect_status 404 GET "${collection}/no-such-seed-record"
  # A malformed token must be rejected without resolving signing keys.
  expect_status 401 GET "$collection" -H 'Authorization: Bearer invalid'
  expect_status 401 GET "${collection}/${id}" -H 'Authorization: Bearer invalid'
done

ticket_path="/api/v1/itsm/tickets"
ticket_id="itsm-tickets-001"
ticket_page="${ticket_path}?page=1&pageSize=1&sort=id"
ticket_seed="$(expect_status 200 GET "$ticket_page")"
ticket_json='{"title":"Denied anonymous smoke write","status":"New","priority":"P3","requesterId":"itsm-employees-001"}'
json=(-H 'Content-Type: application/json')
for role in anonymous DemoAdmin; do
  headers=()
  if [[ "$role" == DemoAdmin ]]; then
    headers=(-H "X-Demo-Role: $role")
  fi
  expect_status 401 POST "$ticket_path" "${headers[@]}" "${json[@]}" -d "$ticket_json"
  expect_status 401 PATCH "${ticket_path}/${ticket_id}" "${headers[@]}" "${json[@]}" \
    -d '{"title":"Denied anonymous smoke update"}'
  expect_status 401 DELETE "${ticket_path}/${ticket_id}?confirm=true" "${headers[@]}"
  expect_status 401 POST /api/v1/demo/reset "${headers[@]}"
done

mcp_headers=("${json[@]}" -H 'Accept: application/json, text/event-stream')
for scenario in itsm crm projects; do
  for capability in readonly readwrite; do
    expect_status 401 POST "/mcp/${capability}/${scenario}" "${mcp_headers[@]}" \
      -d '{"jsonrpc":"2.0","id":1,"method":"tools/list","params":{}}'
  done
done
expect_status 401 POST /mcp/readonly/itsm "${mcp_headers[@]}" \
  -d '{"jsonrpc":"2.0","id":2,"method":"tools/call","params":{"name":"readonly_itsm_list_tickets","arguments":{"page":1,"pageSize":1}}}'
expect_status 401 POST /mcp/readwrite/itsm "${mcp_headers[@]}" -H 'X-Demo-Role: DemoAdmin' \
  -d "{\"jsonrpc\":\"2.0\",\"id\":3,\"method\":\"tools/call\",\"params\":{\"name\":\"readwrite_itsm_create_ticket\",\"arguments\":{\"ticket\":${ticket_json}}}}"

for path in /scenarios /mcp/catalog/readonly/itsm /mcp-activity /mcp-activity/no-such-event /mcp-activity/stream; do
  expect_status 401 GET "/api/v1${path}"
done
expect_status 200 GET "$ticket_page" |
  assert_json "Denied writes must not change the anonymous ticket page." --argjson seed "$ticket_seed" '. == $seed'

stop_api
start_api unset Development
expect_status 403 PATCH /api/v1/settings -H 'X-Demo-Role: DemoEditor' "${json[@]}" \
  -d '{"defaultTheme":"dark"}'
expect_status 400 PATCH /api/v1/settings -H 'X-Demo-Role: DemoAdmin' "${json[@]}" \
  -d '{"defaultTheme":"invalid","anonymousConnectionEnabled":false}'
expect_status 200 GET /api/v1/settings |
  assert_json "Invalid settings update changed state." \
    '.anonymousConnectionEnabled == true and .defaultTheme == "system"'
expect_status 200 PATCH /api/v1/settings -H 'X-Demo-Role: DemoAdmin' "${json[@]}" \
  -d '{"defaultTheme":"dark","anonymousConnectionEnabled":false}' |
  assert_json "Admin settings update failed." \
    '.anonymousConnectionEnabled == false and .defaultTheme == "dark"'

printf 'Production anonymous seed reads and authentication boundaries passed for all scenarios.\n'
