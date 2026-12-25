#!/usr/bin/env bash
# Checks a running demo from the outside: bash tests/smoke.sh http://localhost:8080
set -euo pipefail

site=${1:?Give the address of the site}
cookies=$(mktemp)
trap 'rm -f "$cookies"' EXIT

get() { curl --fail --silent --show-error --cookie "$cookies" --cookie-jar "$cookies" "${@:2}" "$site$1"; }

[ "$(get /health)" = Healthy ]
get /theme/vendor/bootstrap/css/bootstrap.min.css --output /dev/null

token=$(get /Account/Login | sed -n 's/.*name="__RequestVerificationToken" type="hidden" value="\([^"]*\)".*/\1/p' | head -n 1)
curl --fail --silent --show-error --output /dev/null --cookie "$cookies" --cookie-jar "$cookies" \
  --data-urlencode "Email=user@velsoir.com" \
  --data-urlencode "Password=user123" \
  --data-urlencode "__RequestVerificationToken=$token" \
  "$site/Account/Login"

menu=$(get /Menu)
grep -q '/Menu/Details/' <<< "$menu"
logo=$(grep -o '/uploads/caterers/[a-z-]*\.png' <<< "$menu" | head -n 1)
get "$logo" --output /dev/null

echo "The site is healthy, signs in and shows packages with images."
