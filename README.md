# Velsoir Le Goût - CENG 382 Web Project

Velsoir Le Goût is an ASP.NET Core MVC catering marketplace demo project with three roles: Admin, Caterer, and User.

## Public Demo Setup

This repository intentionally does not include real API keys, Gmail app passwords, or private database credentials.

The project is configured so a downloaded copy can still run as a demo:

- The default database connection uses LocalDB.
- Two-factor authentication is disabled by default.
- Google Maps key is empty by default. The site still runs, but map/distance features require a real key.
- Email sending is disabled in practice unless SMTP settings are added.

## Requirements

- .NET SDK
- SQL Server LocalDB or SQL Server Express
- SQL Server Management Studio recommended

## Database Setup

Run the SQL files in the `Queries` folder in this order:

1. `00_DropAndCreateDatabase.sql`
2. `01_CreateSchema.sql`
3. `02_SeedRolesUsersCaterersAnkara.sql`
4. `03_SeedMenuPackages.sql`
5. `04_SeedUniqueFoodAndServiceOptions.sql`
6. `05_SeedUniqueDrinkPackagesTL.sql`
7. `06_SeedCompletedOrdersRatingsAndComments.sql`
8. `07_SeedSystemLogs.sql`
9. `08_VerificationQueries.sql`

You can also run `Run_All_SQLCMD_Mode.sql` in SSMS after enabling:

`Query -> SQLCMD Mode`

## Demo Login

Admin account:

- Email: `velsoirlegout@gmail.com`
- Password: `admin123`

Two-factor authentication is disabled by default for public demo stability.

## Run the Project

From the `Project` folder:

```powershell
dotnet restore
dotnet run
```

Then open the localhost URL shown in the terminal.

## Local Secrets

For local private development, use .NET User Secrets instead of writing secrets into `appsettings.json`.

```powershell
dotnet user-secrets init
```

Set a custom SQL Server Express connection string:

```powershell
dotnet user-secrets set "ConnectionStrings:DefaultConnection" "Server=.\SQLEXPRESS;Database=VelsoirLeGoutDB;Trusted_Connection=True;TrustServerCertificate=True;"
```

Set a Google Maps API key:

```powershell
dotnet user-secrets set "GoogleMaps:ApiKey" "YOUR_REAL_GOOGLE_MAPS_API_KEY"
```

Set Gmail SMTP and enable 2FA:

```powershell
dotnet user-secrets set "EmailSettings:FromEmail" "your-email@gmail.com"
dotnet user-secrets set "EmailSettings:Username" "your-email@gmail.com"
dotnet user-secrets set "EmailSettings:Password" "YOUR_GMAIL_APP_PASSWORD"
dotnet user-secrets set "Security:EnableTwoFactor" "true"
```

## Important Security Note

Never commit real API keys, Gmail app passwords, private database connection strings, or production secrets.
