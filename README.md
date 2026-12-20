# JobTrack

A personal job application tracker built with C#, ASP.NET Core MVC, Bootstrap 5 and Entity Framework Core. Track each role, employer, application date, current status, posting link, notes and time investment.

## Run in Visual Studio on Windows

1. In Visual Studio Installer, install **Visual Studio 2026** with **ASP.NET and web development**, the **.NET 10 SDK** and **SQL Server Express LocalDB**. LocalDB is available under Individual components.
2. In Visual Studio, choose **Clone a repository** and enter `https://github.com/Mohau051/jobtrack.git`.
3. Open **JobTrack.sln**, let NuGet restore packages, choose the **http** profile and press **Ctrl+F5**. The app opens at [localhost:5026](http://localhost:5026).
4. On first launch, EF Core creates the **JobTrack** database and **Applications** table on `(localdb)\MSSQLLocalDB` using your Windows account. You can inspect them in **View → SQL Server Object Explorer**.

## Try the workflow

- Choose **Add application**. Enter a job title, company, date, 90 minutes allocated and 75 minutes spent. Save.
- Select the job title to edit the record. Change the status to Interview and update total time spent to 105 minutes. Time entries are cumulative totals entered manually.
- Open **Time report** to see 1h 45m spent and 15m over budget. The dashboard counts current stages. Offers include accepted roles.
- Restart the app and verify that the application remains. Search by company, filter by status, or use the trash icon to delete a record after confirmation.

## Other SQL configurations

With the .NET 10 SDK installed, run from the repository root using `dotnet run --project JobTrack --launch-profile http`. Linux and macOS default to SQLite. To use SQLite on Windows without LocalDB, run in PowerShell:

```powershell
$env:DatabaseProvider = "Sqlite"
dotnet run --project JobTrack --launch-profile http
```

For Visual Studio, add `"DatabaseProvider": "Sqlite"` to the http profile's environmentVariables in JobTrack/Properties/launchSettings.json. SQLite creates JobTrack.db in the project directory. Each provider stores independent data.

To target another SQL Server, set the environment variables `DatabaseProvider=SqlServer` and `ConnectionStrings__SqlServer` with a connection string for a dedicated database. Keep credentials outside source control. The configured identity must be able to create the database or tables. Startup uses EnsureCreated for initial setup only. Back up your data before schema changes and plan migrations for existing tables.

This is a single-user local app without authentication. Keep it on localhost. Personal records stay in your database and are excluded from Git by default.
