#!/usr/bin/env bash
set -euo pipefail

uuid='[0-9a-fA-F]{8}-[0-9a-fA-F]{4}-[0-9a-fA-F]{4}-[0-9a-fA-F]{4}-[0-9a-fA-F]{12}'
failed=0

require_match() {
  local value=$1 pattern=$2 message=$3
  if [[ ! $value =~ $pattern ]]; then
    printf '::error::%s\n' "$message" >&2
    failed=1
  fi
}

require_match "${RESOURCE_GROUP:-}" '^[a-zA-Z0-9_.()-]{1,90}$' \
  'Set AZURE_RESOURCE_GROUP in the production GitHub environment variables.'
require_match "${ENVIRONMENT_NAME:-}" '^[a-z][a-z0-9-]{1,14}[a-z0-9]$' \
  'Set NOVALABMCP_ENVIRONMENT_NAME in production variables (3-16 lowercase letters, digits, or single interior hyphens; start with a letter).'
if [[ ${ENVIRONMENT_NAME:-} == *--* ]]; then
  printf '::error::The environment prefix cannot contain consecutive hyphens.\n' >&2
  failed=1
fi
require_match "${REGISTRY_NAME:-}" '^[a-z0-9]{5,50}$' \
  'Set NOVALABMCP_REGISTRY_NAME in production variables (5-50 lowercase letters and digits).'
require_match "${CLIENT_ID:-}" "^${uuid}$" \
  'Set ENTRA_CLIENT_ID in production variables (the SPA application ID).'
require_match "${API_SCOPE:-}" '^(api|https)://[^[:space:]]+/[^/[:space:]]+$' \
  'Set ENTRA_API_SCOPE in production variables (the full delegated API scope, including the scope name).'
require_match "${AUDIENCE:-}" "^${uuid}$" \
  'Set ENTRA_API_AUDIENCE in production variables (the API application ID for v2 tokens).'
require_match "${ALLOW_ANONYMOUS_READ:-true}" '^(true|false)$' \
  'Set NOVALABMCP_ALLOW_ANONYMOUS_READ to true or false in production variables.'

exit "$failed"
