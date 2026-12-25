# Decisions

Choices that are not obvious from the code, and why they were made.

## Scope

- This is a portfolio project. It takes no real payments and is not hosted anywhere.
- One MVC app and one SQL Server database. Nothing here needs separate services.

## Design review

- Compare [three directions](docs/design/README.md) using the same ten sample menus before changing the Razor views. The offline previews show the default price including the required drinks choice, so the same package can be compared across layouts. These snapshots have no connection to checkout. The app still uses `PackagePricing`.
- **Gece was chosen for its colours.** The MVC pages share its warm dark palette, Newsreader headings and DM Sans controls. The gallery changes only on request. The catalogue gives filters and guest minimums priority over the gallery.
- **Guests can browse the six newest available packages from approved kitchens.** The home filters apply to these six. Only the package ID is kept through login and two-step verification. The customer catalogue and checkout still require the customer role.
- **Browse prices are per guest before extras.** The app flags paid drinks and itemizes selections in the cart. Availability for a specific date and district is checked at checkout.
- **Turkish is the default.** `Velsoir.Language=en` changes the interface and money display. `MenuPresentation` supplies Turkish search names and illustrative images for the sample menus. Uploaded photos, free text and order records retain their original content.
- **Maps and calls are optional.** Without Maps configuration, hide distance sorting and explain the alternative. The meeting page waits for a user action before contacting Jitsi.

## Money

- **The server works out every price.** The browser sends only option ids and guest counts. `PackagePricing` is the single place that turns them into a total.
- **Checkout can send the total the customer saw.** If the price has changed since, no order is made and the customer confirms again.
- **One order per caterer.** A cart with two caterers becomes two orders, so neither caterer sees the other's items or total. All of them are saved in one transaction, or none are.
- **Each option group says how it is priced.** It is either split between guests or served to everyone. This used to be guessed from the English group name, so renaming a group changed the price.
- **Limits:** options cannot lower a price, an option costs at most 100,000 TL, and an order has at most 10,000 guests.
- **Commission is 10% of what is left after a refund**, and only for completed orders. It is shown, not collected.
- **Emails go out after the order is paid.** A mail failure is logged and never undoes an order.

## Payments

- **The payment company is pretend, but the site treats it like a real one.** `DemoPay` has its own page and reports over HTTP. It moves no money, and neither it nor the site asks for a card.
- **Only a signed notice marks an order as paid.** Coming back from the payment page proves nothing. Notices are signed the way [Standard Webhooks](https://github.com/standard-webhooks/standard-webhooks/blob/main/spec/standard-webhooks.md) describes, and a test checks the code against that project's own example.
- **A notice counts once.** Its id is a database key, and a second notice for a paid payment changes nothing. Notices older than five minutes are refused, so a copied one is useless later.
- **A signed notice must also match**: the wrong amount, currency or payment is refused.
- **A notice that does not arrive is sent again**, as real companies do ([iyzico](https://docs.iyzico.com/en/advanced/webhook), for example).
- **One payment covers the whole cart.** Refunds are per order, because each caterer can decline on their own.
- **An unpaid order holds its day for 30 minutes.** Then it is cancelled and the day is free again. Money that still arrives after that goes straight back.
- **Caterers see an order only once it is paid.**
- **An order counts as refunded when the payment company confirms it.** Until then the page says the money is on its way. A refund without an answer is asked for again.
- **Only an admin settling a reported problem can give back a part.** Calling an order off always gives everything back, and the database allows one refund per order.
- **The signing secret is new on every start**, because both sides run in the same app. A restart also forgets open payment pages, and opening the payment again makes a new one.

## Bookings

- **The caterer decides what fits.** Each one sets events per day, days of notice, blocked dates and the Ankara districts they serve. No districts means all of them. These replaced a straight-line distance, which says little about real travel.
- **Two customers cannot take the last place on a day.** Checkout locks the caterer's row before counting that day's events, so the second customer waits and is then refused. A test runs both at the same time.
- **If one caterer in the cart is not free, nothing is ordered** and the cart is kept.
- **Declined, cancelled and refunded orders free the day.** A disputed one does not.
- **`OrderSteps` lists every allowed step** with who may take it and when. Each step checks the old status while saving, so only one of two simultaneous clicks wins. Every step is kept with the time and the person, or "the system" when an order was not paid in time.
- **A delivered order waits for the customer** or an admin to close it. Only then can it be reviewed.
- **Admins must give a reason** for every step they take on an order.

## Allergens

- **Only the caterer can confirm allergens.** Until then the site says they are not confirmed. It never guesses from a dish name.
- **An order keeps the allergens that were confirmed when it was placed.** Later changes do not rewrite it.
- **A few sample dishes are left unconfirmed on purpose**, to show what that looks like.

## Accounts

- **Links in emails are encrypted instead of stored.** A reset link works for one hour and a confirmation link for 24. A new password makes every older link and session stop working.
- **Pages never say whether an email has an account**, when registering or when asking for a reset. The owner of the address learns it by email.
- **Confirming an address takes a click on the page**, because mail scanners open every link.
- **At most 3 of these emails an hour go to one address**, and 20 can be caused by one visitor. The counts are kept in memory, so a restart clears them.
- **Links start with the `SiteUrl` setting**, not with the address in the request, which a visitor can fake.

## Security

- **New caterers need an admin's approval** before customers see their packages.
- **Uploads are checked by content**, not by file name, and get a new random name.
- **Video rooms use a random token stored on the order**, so a room name cannot be guessed from the order number.
- **Activity logs omit room names.** The admin log query removes private room details from legacy messages before filtering or display. Historical rows remain unchanged in SQL Server, so restrict direct database access.
- **Reviews show "Mert K."**, not the customer's full name.
- **Request logs leave out query strings, headers and bodies**, because they can hold personal data.

## Data

- **Times are stored in UTC** and shown in Istanbul time.
- **Form values use a decimal point on the wire.** On a Turkish server, `55.00` used to be saved as 5500. `UiLanguage.Money` formats display values for readers while the server keeps invariant parsing.
- **The first migration starts from an empty database.** Databases made with the old SQL scripts cannot be upgraded.
- **Older orders and accounts survive the upgrade.** Orders from before bookings use the day they were placed as the event date, orders from before payments get a payment record that matches their status, and existing accounts count as confirmed.
- **Sample data is added only when `DemoDatabase` is true.** Its passwords are public.

## Tests

- **Tests run against real SQL Server**, not an in-memory substitute, so constraints and transactions behave as they do in the app. Each test makes its own database and removes it.
- **The main journeys also run in the Chrome that is already installed**, against the app on a real HTTPS port, so there is no browser to download.
