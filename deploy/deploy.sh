#!/usr/bin/env bash
set -euo pipefail
root=${1:-/opt/bookus}
tag=${2:?Pass the immutable commit SHA}
prefix=${3:?Pass the lowercase GHCR image prefix}
[[ "$tag" =~ ^[a-f0-9]{40}$ ]] || { echo 'Invalid commit SHA'; exit 1; }
[[ "$prefix" =~ ^ghcr.io/[a-z0-9._/-]+$ ]] || { echo 'Invalid GHCR prefix'; exit 1; }
[[ -f "$root/.env" && -d "$root/releases/$tag" ]] || { echo 'Create private .env and stage the release first'; exit 1; }
exec 9>"$root/deploy.lock"
flock -n 9 || { echo 'Another deployment is running'; exit 1; }
export IMAGE_TAG="$tag" IMAGE_PREFIX="$prefix"
release="$root/releases/$tag"
python3 "$release/deploy/validate-env.py" "$root/.env"
dc() { docker compose -p bookus --env-file "$root/.env" -f "$release/docker-compose.yml" "$@"; }
dc config --quiet
dc pull backend frontend
# Fail before changing live services if a manual database upgrade is required.
dc run --rm --no-deps backend --Database:CheckMigrations=true
old_tag=''; old_prefix=''
if [[ -f "$root/active-release.env" ]]; then
  old_tag=$(sed -n 's/^IMAGE_TAG=//p' "$root/active-release.env")
  old_prefix=$(sed -n 's/^IMAGE_PREFIX=//p' "$root/active-release.env")
fi
rollback() {
  echo 'Deployment failed; attempting to keep/restore the previous application images. Database is never rolled back automatically.'
  if [[ "$old_tag" =~ ^[a-f0-9]{40}$ && -f "$root/releases/$old_tag/docker-compose.yml" ]]; then
    IMAGE_TAG="$old_tag" IMAGE_PREFIX="$old_prefix" docker compose -p bookus --env-file "$root/.env" -f "$root/releases/$old_tag/docker-compose.yml" up -d --no-build --wait --wait-timeout 180 proxy backend frontend || true
  fi
}
trap rollback ERR
dc up -d --no-build proxy
dc up -d --no-build --wait --wait-timeout 180 backend frontend
web=$(docker inspect --format '{{range .Config.Env}}{{println .}}{{end}}' "$(dc ps -q proxy)" | sed -n 's/^WEB_DOMAIN=//p')
api=$(docker inspect --format '{{range .Config.Env}}{{println .}}{{end}}' "$(dc ps -q proxy)" | sed -n 's/^API_DOMAIN=//p')
[[ "$web" =~ ^[a-zA-Z0-9.-]+$ && "$api" =~ ^[a-zA-Z0-9.-]+$ ]] || exit 1
for host in "$web" "$api"; do
  curl --fail --silent --show-error --retry 12 --retry-delay 5 "https://$host/health" >/dev/null
  version=$(curl --fail --silent --show-error "https://$host/version")
  printf '%s' "$version" | python3 -c 'import json,sys; assert json.load(sys.stdin)["revision"]==sys.argv[1]' "$tag"
done
curl --fail --silent --show-error --retry 5 --retry-delay 3 "https://$web/Books" >/dev/null
if [[ -n "$old_tag" && "$old_tag" != "$tag" ]]; then
  printf 'IMAGE_TAG=%s\nIMAGE_PREFIX=%s\n' "$old_tag" "$old_prefix" > "$root/previous-release.env"
fi
printf 'IMAGE_TAG=%s\nIMAGE_PREFIX=%s\n' "$tag" "$prefix" > "$root/active-release.env.tmp"
mv "$root/active-release.env.tmp" "$root/active-release.env"
ln -sfn "$release" "$root/current"
trap - ERR
echo "DEPLOYED $tag"
