# Velsoir Le Goût

[![CI](https://github.com/e-yuce/Velsoir-Le-Gout/actions/workflows/ci.yml/badge.svg)](https://github.com/e-yuce/Velsoir-Le-Gout/actions/workflows/ci.yml)

A catering marketplace for Ankara, built with ASP.NET Core MVC, EF Core and SQL Server. Customers can order different dishes for different guests, book a date and follow the order through delivery. Caterers manage menus and capacity. Admins approve kitchens and resolve disputes.

This is a portfolio project. It takes no real payments, and all caterers, customers and reviews are invented.

![Velsoir Le Goût home page with a featured dinner and the latest menus](docs/screenshots/home.png)

[Phone view](docs/screenshots/home-mobile.png) · [Search and compare menus](docs/screenshots/menu.png) · [Event planner](docs/screenshots/planner.png) · [Design process and accessibility checks](docs/design/README.md)

## Start it

You need [Docker](https://docs.docker.com/get-started/get-docker/) with at least 2 GB of memory free for SQL Server.

```
docker compose up --build
```

Open <http://localhost:8080>. The site starts in Turkish. Select **EN** in the header for English. The first start creates the database and sample data. Demo emails arrive at <http://localhost:8025>.

| Role | Email | Password |
| --- | --- | --- |
| Customer | `user@velsoir.com` | `user123` |
| Caterer | `velvetfork@velsoir.com` | `caterer123` |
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

## Try a booking

1. Open **Özel Akşam Yemeği** (Velvet Fork Executive Dinner Package) on the home page. Sign in as the customer to continue with that menu.
2. Keep 20 guests and split the starters between 12 portions of soup and 8 tartlets. Leave the other courses at their defaults. The cart shows the base price, extras and total in TL.
3. Choose a future date, an Ankara district and invented contact details. Try a declined payment, then retry and pay on DemoPay.
4. In a private window, sign in as the caterer above and accept the booking. Refresh **My orders** in the customer window to see the new status.

## What it does

- **Customers** search packages, plan an event from plain text on `/Planner`, choose dishes per guest and see their allergens, book a date and place, pay on a pretend payment page, cancel or report a problem, download a PDF receipt and agreement, join a video call and leave a review.
- **Caterers** create packages with their own option groups, prices and allergens, set when and where they work, and move each order from accepted to delivered.
- **Admins** approve caterers, settle disputes with a full or partial refund, edit any package and read the activity log.

| Split a menu between guests | Book the event |
| --- | --- |
| ![Choosing how many guests get each starter](docs/screenshots/customize.png) | ![Event details next to the order summary and total](docs/screenshots/checkout.png) |

| Accept or decline a booking | Caterer approval |
| --- | --- |
| ![A caterer's received orders with the event details](docs/screenshots/caterer-orders.png) | ![An admin's list of caterers](docs/screenshots/admin-caterers.png) |

The payment page lets you try what usually goes wrong: a payment that fails, one that is reported twice, and one that is reported late. It moves no money and asks for no card.

![The pretend payment page with a button for each case](docs/screenshots/pay.png)

## Event planner (optional AI)

`/Planner` turns a plain Turkish or English description such as `"80 people, garden wedding, June, 15 vegetarians, 60,000 TL"` into a validated event brief, asks only for the missing details, and recommends real packages from SQL Server.

- **Works without an API key.** AI extraction is off by default (`EventPlanner:EnableAi = false`) and falls back automatically to a deterministic Turkish/English parser if no key is set or when a timeout, rate limit, provider error, or monthly budget cap is reached.
- **Database-only prices, availability, and allergens.** Every total uses `PackagePricing` (including required drinks), every availability check uses `BookingRules`, and allergen status uses caterer-confirmed declarations only—unconfirmed dishes are named and flagged rather than guessed.
- **Read-only and untrusted-input safe.** The model only extracts structured JSON through a swappable interface (`IEventBriefModel`) and cannot place orders, charge, cancel, refund, publish, approve, or alter prices. Personal contact/payment details are redacted before outbound calls, prompts are never written to `SystemLogs`, and attacks are tested across 36 Turkish/English evaluations ([PlannerEvalTests](tests/Velsoir.Tests/PlannerEvalTests.cs)) and security guard tests ([PlannerSecurityTests](tests/Velsoir.Tests/PlannerSecurityTests.cs)).

| Plain text to structured brief & missing details | Database-grounded totals, availability & allergen flags |
| --- | --- |
| ![Event planner structured brief and targeted missing-details form](docs/screenshots/planner.png) | ![Recommended database packages with confirmed and unconfirmed allergen badges](docs/screenshots/planner-results.png) |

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
| Video room names were predictable and later appeared in activity logs | Each order has a random room token. New logs omit it, and the admin view hides old links before search and display | [SecurityTests](tests/Velsoir.Tests/SecurityTests.cs) |

[DECISIONS.md](DECISIONS.md) explains the choices behind the design.

## How it is built

ASP.NET Core MVC on .NET 10, EF Core, SQL Server, Razor, Bootstrap and QuestPDF.

| Folder | Contents |
| --- | --- |
| `Project/Controllers`, `Project/Views` | Pages for each role |
| `Project/Services` | Pricing, payments, booking rules, order steps, event planner (`Planner/`), email, PDFs, maps and logging |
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
| `EventPlanner:EnableAi` = `true`, `EventPlanner:ApiKey` | Optional AI brief extraction on `/Planner` (off without both; swap `EventPlanner:Endpoint` and `EventPlanner:Model` for any OpenAI-compatible Chat Completions endpoint) |
| `EventPlanner:MonthlyBudgetUsd`, `EventPlanner:MaxAiRequestsPerHourPerVisitor`, `EventPlanner:TimeoutSeconds` | Monthly spend cap, per-visitor hourly AI limit, and outbound call timeout before falling back to the local parser |

User secrets apply when you start the app without Docker.

## Demo limitations

- Menu descriptions, dish names and reviews keep their original language. Some validation messages, emails, PDFs and log entries are in English.
- Map and distance controls depend on configuration. Checkout checks service districts and capacity independently. Loading a live meeting contacts Jitsi.
- The [browser review](docs/design/README.md#browser-checks) covers Chrome at three widths. Screen-reader and cross-browser testing remain open.
- Automated tests verify the AI planner against real SQL Server, stubbed OpenAI-compatible HTTP responses, and the built-in fallback without making paid third-party API calls.

## License

The code is under the [MIT License](LICENSE). Libraries in `Project/wwwroot/lib`, [photographs and fonts](docs/design/README.md#assets) keep their own licenses.
