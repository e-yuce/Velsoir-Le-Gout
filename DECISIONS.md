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
- **For now an order is saved as Completed and Paid as soon as it is placed**, with the method "Demo (no real payment)". Real order states and a simulated payment page come later.
- **Emails go out after the order is saved.** A mail failure is logged and never undoes an order.

## Security

- **New caterers need an admin's approval** before customers see their packages.
- **Uploads are checked by content**, not by file name, and get a new random name.
- **Video rooms use a random token stored on the order**, so a room name cannot be guessed from the order number.
- **Reviews show "Mert K."**, not the customer's full name.
- **Request logs leave out query strings, headers and bodies**, because they can hold personal data.

## Data

- **Times are stored in UTC** and shown in Istanbul time.
- **Numbers are always parsed with a decimal point.** On a Turkish server, `55.00` used to be saved as 5500. This needs another look when the site is translated.
- **There is one migration, and it starts from an empty database.** Databases made with the old SQL scripts cannot be upgraded.
- **Sample data is added only when `DemoDatabase` is true.** Its passwords are public.

## Tests

- **Tests run against real SQL Server**, not an in-memory substitute, so constraints and transactions behave as they do in the app. Each test makes its own database and removes it.
