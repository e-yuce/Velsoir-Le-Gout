# Decisions

Choices that are not obvious from the code, and why they were made.

## Scope

- This is a portfolio project. It takes no real payments and is not hosted anywhere.
- One MVC app and one SQL Server database. Nothing here needs separate services.

## Money

- **The server works out every price.** The browser sends only option ids and guest counts. `PackagePricing` is the single place that turns them into a total.
- **Checkout can send the total the customer saw.** If the price has changed since, no order is made and the customer confirms again.
- **One order per caterer.** A cart with two caterers becomes two orders, so neither caterer sees the other's items or total. All of them are saved in one transaction, or none are.
- **Each option group says how it is priced.** It is either split between guests or served to everyone. This used to be guessed from the English group name, so renaming a group changed the price.
- **Limits:** options cannot lower a price, an option costs at most 100,000 TL, and an order has at most 10,000 guests.
- **For now the demo payment succeeds at once**, with the method "Demo (no real payment)", and a refund is only recorded on the order. A simulated payment page comes later.
- **Emails go out after the order is saved.** A mail failure is logged and never undoes an order.

## Bookings

- **The caterer decides what fits.** Each one sets events per day, days of notice, blocked dates and the Ankara districts they serve. No districts means all of them. These replaced a straight-line distance, which says little about real travel.
- **Two customers cannot take the last place on a day.** Checkout locks the caterer's row before counting that day's events, so the second customer waits and is then refused. A test runs both at the same time.
- **If one caterer in the cart is not free, nothing is ordered** and the cart is kept.
- **Declined, cancelled and refunded orders free the day.** A disputed one does not.
- **`OrderSteps` lists every allowed step** with who may take it and when. Each step checks the old status while saving, so only one of two simultaneous clicks wins. Every step is kept with the person and the time.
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
- **Reviews show "Mert K."**, not the customer's full name.
- **Request logs leave out query strings, headers and bodies**, because they can hold personal data.

## Data

- **Times are stored in UTC** and shown in Istanbul time.
- **Numbers are always parsed with a decimal point.** On a Turkish server, `55.00` used to be saved as 5500. This needs another look when the site is translated.
- **The first migration starts from an empty database.** Databases made with the old SQL scripts cannot be upgraded.
- **Older orders and accounts survive the upgrade.** Orders from before bookings use the day they were placed as the event date, and existing accounts count as confirmed.
- **Sample data is added only when `DemoDatabase` is true.** Its passwords are public.

## Tests

- **Tests run against real SQL Server**, not an in-memory substitute, so constraints and transactions behave as they do in the app. Each test makes its own database and removes it.
- **The main journeys also run in the Chrome that is already installed**, against the app on a real HTTPS port, so there is no browser to download.
