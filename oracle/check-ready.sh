#!/bin/bash
# La BD debe estar abierta y la cuenta de aplicación debe poder leer USUARIOS.
set -e
healthcheck.sh >/dev/null 2>&1
sqlplus -L -s /nolog >/dev/null 2>&1 <<SQL
WHENEVER SQLERROR EXIT FAILURE ROLLBACK
WHENEVER OSERROR EXIT FAILURE ROLLBACK
CONNECT SIGE/"${APP_USER_PASSWORD}"@//localhost:1521/FREEPDB1
SELECT COUNT(*) FROM USUARIOS;
EXIT SUCCESS
SQL
