#!/bin/bash
set -euo pipefail
run_sql(){ sqlplus -L -s /nolog <<SQL
WHENEVER SQLERROR EXIT FAILURE ROLLBACK
WHENEVER OSERROR EXIT FAILURE ROLLBACK
CONNECT SIGE/"${APP_USER_PASSWORD}"@//oracle:1521/FREEPDB1
@/opt/sige/sql/$1
SQL
}
run_sql 03-integracion.sql
if [[ "${QA_DEFECTS:-false}" != true ]]; then run_sql 04-indices.sql; fi
