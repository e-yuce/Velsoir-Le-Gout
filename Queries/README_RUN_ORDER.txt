Velsoir Le Goût - SQL scripts to recreate the database from scratch

Run order:
1. 00_DropAndCreateDatabase.sql
2. 01_CreateSchema.sql
3. 02_SeedRolesUsersCaterersAnkara.sql
4. 03_SeedMenuPackages.sql
5. 04_SeedUniqueFoodAndServiceOptions.sql
6. 05_SeedUniqueDrinkPackagesTL.sql
7. 06_SeedCompletedOrdersRatingsAndComments.sql
8. 07_SeedSystemLogs.sql
9. 08_VerificationQueries.sql

Optional:
- Run_All_SQLCMD_Mode.sql can run everything, but in SSMS you must enable:
  Query -> SQLCMD Mode

Demo login account:
- Admin: velsoirlegout@gmail.com / admin123

Public repository notes:
- Real API keys, Gmail app passwords, and private connection strings are not included.
- 2FA is disabled by default so the demo can be opened without Gmail SMTP secrets.
- Google Maps API key is empty by default. The site still runs, but map/distance features need a real key.

Default local database connection in appsettings.json:
- Server=(localdb)\MSSQLLocalDB;Database=VelsoirLeGoutDB;Trusted_Connection=True;TrustServerCertificate=True;

If you use SQL Server Express instead of LocalDB, change the DefaultConnection value in Project/appsettings.json, or use User Secrets:

dotnet user-secrets set "ConnectionStrings:DefaultConnection" "Server=.\SQLEXPRESS;Database=VelsoirLeGoutDB;Trusted_Connection=True;TrustServerCertificate=True;"

To enable Google Maps locally:

dotnet user-secrets set "GoogleMaps:ApiKey" "YOUR_REAL_GOOGLE_MAPS_API_KEY"

To enable email and 2FA locally:

dotnet user-secrets set "EmailSettings:FromEmail" "your-email@gmail.com"
dotnet user-secrets set "EmailSettings:Username" "your-email@gmail.com"
dotnet user-secrets set "EmailSettings:Password" "YOUR_GMAIL_APP_PASSWORD"
dotnet user-secrets set "Security:EnableTwoFactor" "true"

Important:
- 00_DropAndCreateDatabase.sql deletes the existing VelsoirLeGoutDB.
- Caterer logos are referenced from /uploads/caterers/*.png.
  Place logo files in Project/wwwroot/uploads/caterers/.
- Do not scaffold with a real connection string and commit the generated OnConfiguring method.
- If you scaffold again, use Name=ConnectionStrings:DefaultConnection or delete the generated OnConfiguring connection string before pushing.
