#!/usr/bin/env bash
set -euo pipefail
cd "$(dirname "$0")/.."
if [[ -e .env ]]; then
  echo '.env ya existe; no se modificó. Revisa sus variables antes de continuar.' >&2
  exit 1
fi
umask 077
sys="SgA1$(openssl rand -hex 12)"
app="SgA1$(openssl rand -hex 12)"
jwt="$(openssl rand -hex 32)"
sed -e "s/^ORACLE_SYS_PASSWORD=$/ORACLE_SYS_PASSWORD=$sys/" \
    -e "s/^ORACLE_APP_PASSWORD=$/ORACLE_APP_PASSWORD=$app/" \
    -e "s/^JWT_SECRET=$/JWT_SECRET=$jwt/" .env.example > .env
chmod 600 .env
echo '.env generado. Configura DOMAIN para EC2; no compartas las credenciales.'
