#!/usr/bin/env bash
# Checks a running demo from the outside: bash tests/smoke.sh http://localhost:8080
# Add the address of Mailpit to check emails too: bash tests/smoke.sh http://localhost:8080 http://localhost:8025
set -euo pipefail

site=${1:?Give the address of the site}
mail=${2:-}
cookies=$(mktemp)
trap 'rm -f "$cookies"' EXIT
trap 'echo "Failed at line $LINENO" >&2' ERR

get() { curl --fail --silent --show-error --cookie "$cookies" --cookie-jar "$cookies" "${@:2}" "$site$1"; }

[ "$(get /health)" = Healthy ]
get /lib/bootstrap/dist/css/bootstrap.min.css --output /dev/null

# Sends the form on page $1 to $2 and prints the path it redirects to.
post() {
  local token next
  token=$(get "$1" | sed -n 's/.*name="__RequestVerificationToken" type="hidden" value="\([^"]*\)".*/\1/p' | head -n 1)
  next=$(get "$2" --output /dev/null --write-out '%{redirect_url}' --data-urlencode "__RequestVerificationToken=$token" "${@:3}")
  echo "${next#"$site"}"
}

post /Account/Login /Account/Login --data-urlencode "Email=user@velsoir.com" --data-urlencode "Password=user123" > /dev/null
orders=$(get /Orders/MyOrders)
grep -q 'class="ord-filter"' <<< "$orders"

menu=$(get /Menu)
grep -q '/Menu/Details/' <<< "$menu"
photo=$(grep -o '/images/menus/[a-z-]*\.webp' <<< "$menu" | head -n 1)
get "$photo" --output /dev/null

echo "The site is healthy, signs in and shows packages with images."

planner_token=$(get /Planner | sed -n 's/.*name="__RequestVerificationToken" type="hidden" value="\([^"]*\)".*/\1/p' | head -n 1)
planner_html=$(get /Planner --data-urlencode "__RequestVerificationToken=$planner_token" --data-urlencode "Prompt=80 people, garden wedding, June, 15 vegetarians, 60,000 TL")
grep -q 'class="planner-card"' <<< "$planner_html"
grep -q '/Menu/Details/' <<< "$planner_html"
echo "The event planner recommends real database packages without an API key."

if [ -n "$mail" ]; then
  post /Account/ForgotPassword /Account/ForgotPassword --data-urlencode "Email=user@velsoir.com" > /dev/null
  message=$(curl --fail --silent --show-error --retry 10 --retry-delay 1 --retry-all-errors "$mail/view/latest.txt")
  grep -qF "$site/Account/ResetPassword?token=" <<< "$message"
  echo "A password reset email arrives with a link to the site."
fi

# Book the first package with the choices its page starts with, and pay. Every run adds one order.
package=$(grep -o '/Menu/Details/[0-9]*' <<< "$menu" | head -n 1)
choices=()
while read -r choice; do
  choices+=(--data-urlencode "$choice")
done < <(get "$package" | tr -s '[:space:]' ' ' | grep -oE '<(input|select|option)[^>]*>' | awk '
  function attribute(key) { return match($0, " " key "=\"[^\"]*\"") ? substr($0, RSTART + length(key) + 3, RLENGTH - length(key) - 4) : "" }
  /^<select/ { list = attribute("name"); next }
  /^<option/ { if (/ selected/) print list "=" attribute("value"); next }
  /type="(radio|checkbox)"/ && !/ checked/ { next }
  attribute("name") ~ /^(menuItemId|quantity|optionQuantities|singleChoices|selectedCustomizationOptionIds)/ { print attribute("name") "=" attribute("value") }')

[ "$(post "$package" /Cart/Add "${choices[@]}")" = /Cart ]
pay=$(post /Payment/Checkout /Payment/Checkout \
  --data-urlencode "Event.Date=${VELSOIR_SMOKE_DATE:-$(date -d '+60 days' +%F)}" --data-urlencode "Event.Time=18:30" \
  --data "Event.District=%C3%87ankaya" --data-urlencode "Event.Address=Test Street 1" \
  --data-urlencode "Event.ContactName=Test Customer" --data-urlencode "Event.ContactPhone=05000000000")
[[ $pay == /Payment/Pay/* ]]
provider=$(get "$pay" --output /dev/null --write-out '%{redirect_url}')
provider=${provider#"$site"}
[ "$(post "$provider" "$provider" --data-urlencode "choice=Pay")" = "/Payment/Result/${pay##*/}" ]
[ "$(get "/Payment/State/${pay##*/}")" = Paid ]
echo "A package can be booked, and the payment notice reaches the site."
