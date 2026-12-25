# Velsoir Le Goût

[![CI](https://github.com/e-yuce/Velsoir-Le-Gout/actions/workflows/ci.yml/badge.svg)](https://github.com/e-yuce/Velsoir-Le-Gout/actions/workflows/ci.yml)

A catering marketplace for Ankara. Customers pick a package, split the menu between their guests and book an event. Caterers accept or decline bookings and manage their packages, and an admin approves new caterers and settles problems.

This is a portfolio project. It takes no real payments, and all caterers, customers and reviews are invented.

![Catering packages with prices and ratings](docs/screenshots/menu.png)

## Start it

You need [Docker](https://docs.docker.com/get-started/get-docker/) with at least 2 GB of memory free for SQL Server.

```
docker compose up --build
```

Open <http://localhost:8080>. The database and sample data are created on the first start. Every email the site sends is caught at <http://localhost:8025>.

| Role | Email | Password |
| --- | --- | --- |
| Customer | `user@velsoir.com` | `user123` |
| Caterer | `azureplate@velsoir.com` | `caterer123` |
| Admin | `admin@velsoir.com` | `admin123` |

These passwords are public, so run the demo only on your own computer. `docker compose down -v` removes it with its data.

<details>
<summary>Start it without Docker (Windows)</summary>

You need the [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0) and [SQL Server LocalDB](https://learn.microsoft.com/en-us/sql/database-engine/configure-windows/sql-server-express-localdb).

```
dotnet run --project Project --launch-profile http
```

Open <http://localhost:5023>. Emails are written to the console instead of being sent.

</details>

## What it does

- **Customers** search packages, choose dishes per guest and see their allergens, book a date and place, pay on a pretend payment page, cancel or report a problem, download a PDF receipt and agreement, join a video call and leave a review.
- **Caterers** create packages with their own option groups, prices and allergens, set when and where they work, and move each order from accepted to delivered.
- **Admins** approve caterers, settle disputes with a full or partial refund, edit any package and read the activity log.

| Split a menu between guests | Book the event |
| --- | --- |
| ![Choosing how many guests get each starter](docs/screenshots/customize.png) | ![Event details next to the order summary with allergens](docs/screenshots/checkout.png) |

| Accept or decline a booking | Caterer approval |
| --- | --- |
| ![A caterer's received orders with the event details](docs/screenshots/caterer-orders.png) | ![An admin's list of caterers](docs/screenshots/admin-caterers.png) |

The payment page lets you try what usually goes wrong: a payment that fails, one that is reported twice, and one that is reported late. It moves no money and asks for no card.

![The pretend payment page with a button for each case](docs/screenshots/pay.png)

## Problems worth reading about

The first version worked in a demo but had serious bugs. Each fix below has a test.

| Problem | Fix | Tests |
| --- | --- | --- |
| A customer could edit the cart cookie and pay 600 TL for a 29,600 TL order | The server works out every price from the database | [SecurityTests](tests/Velsoir.Tests/SecurityTests.cs) |
| A checkout that failed halfway left a paid order with items missing | Everything is saved in one transaction, or nothing is | [MoneyTests](tests/Velsoir.Tests/MoneyTests.cs) |
| Every order was saved as completed at once, so a meal could be reviewed before it was cooked | Orders move step by step, and each step checks who may take it and when | [OrderStepTests](tests/Velsoir.Tests/OrderStepTests.cs) |
| Renaming an option group changed the price | Each group stores how it is priced | [MoneyTests](tests/Velsoir.Tests/MoneyTests.cs) |
| Sending a fake IP header avoided the login lockout | Forwarded headers are trusted only from a known proxy | [SecurityTests](tests/Velsoir.Tests/SecurityTests.cs) |
| Every order was marked as paid without any payment | Only a signed notice from the payment page counts, once, and only for the right amount | [PaymentTests](tests/Velsoir.Tests/PaymentTests.cs) |
| Video room names could be worked out from the source code | Each order has a random room token | [SecurityTests](tests/Velsoir.Tests/SecurityTests.cs) |

[DECISIONS.md](DECISIONS.md) explains the choices behind the design.

## How it is built

ASP.NET Core MVC on .NET 10, EF Core, SQL Server, Razor, Bootstrap and QuestPDF.

| Folder | Contents |
| --- | --- |
| `Project/Controllers`, `Project/Views` | Pages for each role |
| `Project/Services` | Pricing, payments, booking rules, order steps, email, PDFs, maps and logging |
| `Project/Data` | Sample data |
| `Project/Migrations` | Database schema |
| `tests/Velsoir.Tests` | Tests that run the real app against SQL Server |

`/health` reports whether the app can reach its database.

## Tests

```
dotnet test --solution Velsoir.sln
```

The tests need Google Chrome and LocalDB. To use another server, set `VELSOIR_TEST_SQL` to its connection string. Each test creates its own database and deletes it afterwards.

GitHub Actions runs the tests on every push, then starts the Docker demo, signs in, checks that an email arrives, and books and pays for a package.

## Optional settings

Everything above works without these. Keep keys out of the repository by using [user secrets](https://learn.microsoft.com/en-us/aspnet/core/security/app-secrets):

```
dotnet user-secrets --project Project set "GoogleMaps:ApiKey" "<key>"
```

| Setting | Turns on |
| --- | --- |
| `GoogleMaps:ApiKey` | The map and driving distances |
| `EmailSettings:FromEmail`, `EmailSettings:Username`, `EmailSettings:Password` | Real emails (Gmail by default) |
| `SiteUrl` | Links in emails. Required outside Development, for example `https://example.com` |
| `Security:EnableTwoFactor` = `true` | A sign-in code by email, which needs the email settings |

User secrets apply when you start the app without Docker.

## Not finished yet

- The site is in English only, and some pages scroll sideways on a phone.

## License

The code is under the [MIT License](LICENSE). Libraries in `Project/wwwroot/lib` keep their own licenses.
