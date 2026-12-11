#!/bin/sh
set -eu
for val in "$ENTRA_TENANT_ID" "$ENTRA_SPA_CLIENT_ID" "$ENTRA_API_CLIENT_ID"; do
  echo "$val" | grep -Eq '^[0-9a-fA-F]{8}-[0-9a-fA-F]{4}-[0-9a-fA-F]{4}-[0-9a-fA-F]{4}-[0-9a-fA-F]{12}$' || { echo 'Entra IDs invalid'; exit 1; }
done
printf '%s' "$B2C_DOMAIN" | grep -Eq '^[a-zA-Z0-9-]+\.b2clogin\.com$' || exit 1
printf '%s' "$B2C_TENANT" | grep -Eq '^[a-zA-Z0-9-]+\.onmicrosoft\.com$' || exit 1
printf '%s' "$B2C_POLICY" | grep -Eq '^[a-zA-Z0-9_-]+$' || exit 1
printf '%s' "$B2C_SCOPE" | grep -Eq '^https://[a-zA-Z0-9.-]+/[a-zA-Z0-9._/-]+/access_as_user$' || exit 1
printf '{"tenant":"%s","spa":"%s","api":"%s","b2cDomain":"%s","b2cTenant":"%s","b2cPolicy":"%s","scope":"%s"}\n' "$ENTRA_TENANT_ID" "$ENTRA_SPA_CLIENT_ID" "$ENTRA_API_CLIENT_ID" "$B2C_DOMAIN" "$B2C_TENANT" "$B2C_POLICY" "$B2C_SCOPE" > /srv/config.json
exec caddy run --config /etc/caddy/Caddyfile --adapter caddyfile
