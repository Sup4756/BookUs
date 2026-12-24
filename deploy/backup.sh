#!/usr/bin/env bash
set -euo pipefail
stamp=$(date -u +%Y%m%dT%H%M%SZ)
file="BookUs_Demo-$stamp.bak"
"$(dirname "$0")/compose.sh" exec -T sqlserver bash -c 'export SQLCMDPASSWORD="$MSSQL_SA_PASSWORD"; /opt/mssql-tools18/bin/sqlcmd -S localhost -U sa -C -b -Q "$1"' -- "BACKUP DATABASE [BookUs_Demo] TO DISK=N'/var/opt/mssql/backup/$file' WITH COPY_ONLY, CHECKSUM; RESTORE VERIFYONLY FROM DISK=N'/var/opt/mssql/backup/$file' WITH CHECKSUM;"
echo "Verified backup: /opt/bookus/backups/$file. Copy it privately off this EC2; never upload to GitHub."
