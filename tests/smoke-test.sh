#!/usr/bin/env bash
set -euo pipefail

api_base="${API_BASE_URL:-http://localhost:5290}"
role="${DEMO_ROLE:-DemoEditor}"

request() {
  curl --fail-with-body --silent --show-error "$@"
}

mcp_call() {
  local endpoint="$1"
  local payload="$2"
  local response
  response="$(request \
    -H "X-Demo-Role: ${role}" \
    -H 'Content-Type: application/json' \
    -H 'Accept: application/json, text/event-stream' \
    -d "$payload" \
    "${api_base}/mcp/${endpoint}")"
  printf '%s\n' "$response" |
    sed -n 's/^data: //p' |
    head -n 1 |
    jq -e '.result | has("isError") | not' >/dev/null
}

request "${api_base}/health/live" >/dev/null

for scenario_entity in \
  'itsm tickets 40' \
  'crm accounts 25' \
  'projects projects 12' \
  'hr leave-requests 25' \
  'procurement purchase-orders 25'
do
  read -r scenario entity minimum <<<"$scenario_entity"
  count="$(request \
    -H "X-Demo-Role: ${role}" \
    "${api_base}/api/v1/${scenario}/${entity}?page=1&pageSize=1" |
    jq -r '.totalCount')"
  if (( count < minimum )); then
    printf 'Expected at least %s %s/%s records; found %s\n' \
      "$minimum" "$scenario" "$entity" "$count" >&2
    exit 1
  fi
done

for capability_scenario in \
  'read itsm read_itsm_ write_itsm_' \
  'write itsm write_itsm_ read_itsm_' \
  'read crm read_crm_ write_crm_' \
  'write crm write_crm_ read_crm_' \
  'read projects read_pm_ write_pm_' \
  'write projects write_pm_ read_pm_' \
  'read hr read_hr_ write_hr_' \
  'write hr write_hr_ read_hr_' \
  'read procurement read_procurement_ write_procurement_' \
  'write procurement write_procurement_ read_procurement_'
do
  read -r capability scenario expected forbidden <<<"$capability_scenario"
  response="$(request \
    -H 'Content-Type: application/json' \
    -H 'Accept: application/json, text/event-stream' \
    -d '{"jsonrpc":"2.0","id":1,"method":"tools/list","params":{}}' \
    "${api_base}/mcp/${capability}/${scenario}")"
  printf '%s\n' "$response" |
    sed -n 's/^data: //p' |
    head -n 1 |
    jq -e --arg expected "$expected" --arg forbidden "$forbidden" \
      '.result.tools | length > 0 and all(.name | startswith($expected)) and all(.name | startswith($forbidden) | not)' \
      >/dev/null
done

mcp_call read/itsm \
  '{"jsonrpc":"2.0","id":2,"method":"tools/call","params":{"name":"read_itsm_list_tickets","arguments":{"page":1,"pageSize":1}}}'
mcp_call read/crm \
  '{"jsonrpc":"2.0","id":3,"method":"tools/call","params":{"name":"read_crm_list_accounts","arguments":{"page":1,"pageSize":1}}}'
mcp_call read/projects \
  '{"jsonrpc":"2.0","id":4,"method":"tools/call","params":{"name":"read_pm_list_projects","arguments":{"page":1,"pageSize":1}}}'
mcp_call read/hr \
  '{"jsonrpc":"2.0","id":20,"method":"tools/call","params":{"name":"read_hr_list_leave_requests","arguments":{"page":1,"pageSize":1,"filterBy":"status","filter":"Pending"}}}'
mcp_call read/procurement \
  '{"jsonrpc":"2.0","id":21,"method":"tools/call","params":{"name":"read_procurement_list_inventory","arguments":{"page":1,"pageSize":1,"sort":"name"}}}'

mcp_result() {
  request \
    -H "X-Demo-Role: ${role}" \
    -H 'Content-Type: application/json' \
    -H 'Accept: application/json, text/event-stream' \
    -d "$2" \
    "${api_base}/mcp/$1" |
    sed -n 's/^data: //p' |
    head -n 1
}

mcp_result read/itsm '{"jsonrpc":"2.0","id":10,"method":"tools/list","params":{}}' |
  jq -e '.result.tools[] | select(.name == "read_itsm_list_tickets")
    | .title == "List IT tickets" and .annotations.readOnlyHint == true
      and .annotations.openWorldHint == false and (.inputSchema.properties.sort.description | length > 0)' >/dev/null
mcp_result read/itsm \
  '{"jsonrpc":"2.0","id":11,"method":"tools/call","params":{"name":"read_itsm_list_tickets","arguments":{"pageSize":3,"sort":"id","order":"desc"}}}' |
  jq -e '(.result | has("isError") | not) and (.result.content[0].text | fromjson | [.items[].id] | . == (sort | reverse))' >/dev/null
mcp_result read/itsm \
  '{"jsonrpc":"2.0","id":12,"method":"tools/call","params":{"name":"read_itsm_list_tickets","arguments":{"order":"sideways"}}}' |
  jq -e '.result.isError == true and (.result.content[0].text | contains("asc"))' >/dev/null

denied_write="$(request \
  -H 'X-Demo-Role: DemoViewer' \
  -H 'Content-Type: application/json' \
  -H 'Accept: application/json, text/event-stream' \
  -d '{"jsonrpc":"2.0","id":8,"method":"tools/call","params":{"name":"write_itsm_create_ticket","arguments":{"ticket":{"title":"Denied smoke test","status":"New","priority":"P3","requesterId":"itsm-employees-001"}}}}' \
  "${api_base}/mcp/write/itsm")"
printf '%s\n' "$denied_write" |
  sed -n 's/^data: //p' |
  head -n 1 |
  jq -e '.result.isError == true' >/dev/null

ticket_name="Smoke-${RANDOM}-ticket"
lead_name="Smoke-${RANDOM}-lead"
task_name="Smoke-${RANDOM}-task"
project_id="$(request \
  -H "X-Demo-Role: ${role}" \
  "${api_base}/api/v1/projects/projects?page=1&pageSize=1" |
  jq -r '.items[0].id')"

mcp_call write/itsm \
  "{\"jsonrpc\":\"2.0\",\"id\":5,\"method\":\"tools/call\",\"params\":{\"name\":\"write_itsm_create_ticket\",\"arguments\":{\"ticket\":{\"title\":\"${ticket_name}\",\"status\":\"New\",\"priority\":\"P3\",\"requesterId\":\"itsm-employees-001\"}}}}"
mcp_call write/crm \
  "{\"jsonrpc\":\"2.0\",\"id\":6,\"method\":\"tools/call\",\"params\":{\"name\":\"write_crm_create_lead\",\"arguments\":{\"lead\":{\"name\":\"${lead_name}\"}}}}"
mcp_call write/projects \
  "{\"jsonrpc\":\"2.0\",\"id\":7,\"method\":\"tools/call\",\"params\":{\"name\":\"write_pm_create_task\",\"arguments\":{\"task\":{\"name\":\"${task_name}\",\"projectId\":\"${project_id}\"}}}}"

for scenario in hr procurement; do
  if [[ "$scenario" == hr ]]; then
    tool="write_hr_create_leave_request"
    args='{"request":{"name":"Smoke leave","employeeId":"hr-employees-001","startDate":"2027-01-18","endDate":"2027-01-22","status":"Pending"}}'
    entity="leave-requests"
    update_tool="write_hr_update_leave_request"
    delete_tool="write_hr_delete_leave_request"
    status="Approved"
  else
    tool="write_procurement_create_purchase_order"
    args='{"order":{"name":"Smoke purchase","supplierId":"procurement-suppliers-001","itemId":"procurement-inventory-001","quantity":10,"unitPrice":125,"status":"Draft"}}'
    entity="purchase-orders"
    update_tool="write_procurement_update_purchase_order"
    delete_tool="write_procurement_delete_purchase_order"
    status="Submitted"
  fi
  payload="$(jq -nc --arg tool "$tool" --argjson args "$args" \
    '{jsonrpc:"2.0",id:22,method:"tools/call",params:{name:$tool,arguments:$args}}')"
  created="$(mcp_result "write/$scenario" "$payload" |
    jq -er 'select(.result.isError != true) | .result.content[0].text | fromjson | .id')"
  mcp_call "write/$scenario" "$(jq -nc --arg tool "$update_tool" --arg id "$created" --arg status "$status" \
    '{jsonrpc:"2.0",id:23,method:"tools/call",params:{name:$tool,arguments:{id:$id,changes:{status:$status}}}}')"
  request -H "X-Demo-Role: ${role}" "${api_base}/api/v1/${scenario}/${entity}/${created}" |
    jq -e --arg status "$status" '.status == $status' >/dev/null
  mcp_call "write/$scenario" "$(jq -nc --arg tool "$delete_tool" --arg id "$created" \
    '{jsonrpc:"2.0",id:24,method:"tools/call",params:{name:$tool,arguments:{id:$id,confirm:true}}}')"
done

request -H "X-Demo-Role: ${role}" \
  "${api_base}/api/v1/mcp-activity?page=1&pageSize=50" |
  jq -e '.totalCount >= 7 and .masked == false and any(.items[]; .outcome == "Forbidden")
    and all(.items[]; (.url | startswith("http")) and (.url | contains("/mcp/")))' >/dev/null

printf 'REST and MCP smoke checks passed for ITSM, CRM, Projects, HR, and Procurement.\n'
