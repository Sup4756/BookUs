#!/usr/bin/env bash
set -euo pipefail
# Run only after restoring BookUs_Demo. Password is expanded inside the SQL container, never printed.
"$(dirname "$0")/compose.sh" exec -T sqlserver bash -s <<'BASH'
set -eu
[[ "$BOOKUS_APP_PASSWORD" =~ ^[A-Za-z0-9_@%+=!.-]{20,128}$ ]] || { echo "Use a 20+ character app password with safe ASCII characters"; exit 1; }
export SQLCMDPASSWORD="$MSSQL_SA_PASSWORD"
/opt/mssql-tools18/bin/sqlcmd -S localhost -U sa -C -b <<SQL
IF DB_ID(N'BookUs_Demo') IS NULL THROW 50000, 'Restore BookUs_Demo first', 1;
IF SUSER_ID(N'bookus_app') IS NULL EXEC(N'CREATE LOGIN [bookus_app] WITH PASSWORD = N''${BOOKUS_APP_PASSWORD}'', CHECK_POLICY=ON');
USE [BookUs_Demo];
IF USER_ID(N'bookus_app') IS NULL CREATE USER [bookus_app] FOR LOGIN [bookus_app];
ALTER USER [bookus_app] WITH LOGIN = [bookus_app];
ALTER ROLE db_datareader ADD MEMBER [bookus_app];
ALTER ROLE db_datawriter ADD MEMBER [bookus_app];
GRANT EXECUTE TO [bookus_app];
SQL
BASH
