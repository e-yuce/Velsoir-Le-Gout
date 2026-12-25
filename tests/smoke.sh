#!/usr/bin/env bash
# Checks a running demo from the outside: bash tests/smoke.sh http://localhost:8080
# Add the address of Mailpit to check emails too: bash tests/smoke.sh http://localhost:8080 http://localhost:8025
set -euo pipefail

site=${1:?Give the address of the site}
mail=${2:-}
cookies=$(mktemp)
trap 'rm -f "$cookies"' EXIT

get() { curl --fail --silent --show-error --cookie "$cookies" --cookie-jar "$cookies" "${@:2}" "$site$1"; }

[ "$(get /health)" = Healthy ]
get /lib/bootstrap/dist/css/bootstrap.min.css --output /dev/null

post() {
  local token
  token=$(get "$1" | sed -n 's/.*name="__RequestVerificationToken" type="hidden" value="\([^"]*\)".*/\1/p' | head -n 1)
  get "$1" --output /dev/null --data-urlencode "__RequestVerificationToken=$token" "${@:2}"
}

post /Account/Login --data-urlencode "Email=user@velsoir.com" --data-urlencode "Password=user123"
orders=$(get /Orders/MyOrders)
grep -q "My Orders</h2>" <<< "$orders"

menu=$(get /Menu)
grep -q '/Menu/Details/' <<< "$menu"
logo=$(grep -o '/uploads/caterers/[a-z-]*\.png' <<< "$menu" | head -n 1)
get "$logo" --output /dev/null

echo "The site is healthy, signs in and shows packages with images."

if [ -n "$mail" ]; then
  post /Account/ForgotPassword --data-urlencode "Email=user@velsoir.com"
  message=$(curl --fail --silent --show-error --retry 10 --retry-delay 1 --retry-all-errors "$mail/view/latest.txt")
  grep -qF "$site/Account/ResetPassword?token=" <<< "$message"
  echo "A password reset email arrives with a link to the site."
fi
