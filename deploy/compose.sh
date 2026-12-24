#!/usr/bin/env bash
set -euo pipefail
root=${BOOKUS_ROOT:-/opt/bookus}
if [[ -f "$root/active-release.env" ]]; then
  set -a; source "$root/active-release.env"; set +a
fi
exec docker compose -p bookus --env-file "$root/.env" -f "$root/current/docker-compose.yml" "$@"
