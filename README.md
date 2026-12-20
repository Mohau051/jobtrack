# JobTrack

A personal job application tracker built with C#, ASP.NET Core MVC, Bootstrap 5 and Entity Framework Core. Track each role, employer, application date, current status, posting link, notes and time investment.

## Run in Visual Studio on Windows

1. In Visual Studio Installer, install **Visual Studio 2026** with **ASP.NET and web development**, the **.NET 10 SDK** and **SQL Server Express LocalDB**. LocalDB is available under Individual components.
2. In Visual Studio, choose **Clone a repository** and enter `https://github.com/Mohau051/jobtrack.git`.
3. Open **JobTrack.sln**, let NuGet restore packages, choose the **http** profile and press **Ctrl+F5**. The app opens at [localhost:5026](http://localhost:5026).
4. On first launch, EF Core creates the **JobTrack** database with **Applications** and **Sessions** tables on `(localdb)\MSSQLLocalDB` using your Windows account. You can inspect them in **View → SQL Server Object Explorer**.

## Try the workflow

- Choose **Add application**. Enter a job title, company, date, 90 minutes allocated and 75 manual minutes. Save.
- Select the job title to edit the record. Change the status to Interview and update manual time to 105 minutes.
- Open **Time report** to see 1h 45m spent and 15m over budget. The dashboard counts current stages. Offers include accepted roles.
- Restart the app and verify that the application remains. Search by company, filter by status, or use the trash icon to delete a record after confirmation.

## To-do & goals

- Open **To-do & goals → Add to-do** to save a job before submitting. Add an optional reminder in the local time of the computer running JobTrack. Choose the pencil to change or clear it.
- Keep JobTrack open in a browser tab. The app checks for due reminders every 15 seconds and when the window regains focus. A suspended tab can delay alerts. If the app is closed, missed reminders appear when it reopens.
- Choose **Snooze 10 min** or **Dismiss** on the pop-up. Supported browsers also offer **Enable desktop alerts** on localhost or HTTPS. This can display the company and job title on your screen. Browser and OS settings control delivery.
- Use **Timer** to track preparation. **Mark applied** moves the job into Applications with today's date, cancels its reminder and keeps its sessions. You can correct the submission date in Applications.
- Set a daily goal, monthly goal or both. Save a blank field to disable that goal. Progress counts submitted applications by application date, including later status changes. Pending to-dos do not count. Targets repeat each calendar day and month.
- On first launch after updating, the app adds a reminder column and a Goals table to existing JobTrack databases.

## Focus timer

1. Save an application, then select its clock icon or choose **Timer** and select a job.
2. Pick 15, 25, 45 or 60 minutes, or enter any whole number from 1 to 240. Choose **Start session**. Only one session can be open at a time.
3. **Pause** excludes breaks. **Resume** continues the countdown. **Finish & save** records elapsed time if you finish early. At zero the session ends automatically.
4. Check **Session history** and **Time report**. Recorded seconds are added to manual minutes. Enter only time worked outside the timer in the manual field.

The server saves the session and deadline immediately. You can navigate away, close the tab or restart the app. Reopen Timer to see the current state. The countdown includes time away until the deadline unless paused. Opening a job or visiting an external job board does not start tracking.

The responsive controls fit phone, tablet and desktop screens. Separate local installations have independent databases. Deleting an application also deletes its sessions.

**Upgrading from the initial release** — Back up the database, pull main and run the app. Startup adds the Sessions table to existing JobTrack databases without changing manual minutes.

## Other SQL configurations

With the .NET 10 SDK installed, run from the repository root using `dotnet run --project JobTrack --launch-profile http`. Linux and macOS default to SQLite. To use SQLite on Windows without LocalDB, run in PowerShell:

```powershell
$env:DatabaseProvider = "Sqlite"
dotnet run --project JobTrack --launch-profile http
```

For Visual Studio, add `"DatabaseProvider": "Sqlite"` to the http profile's environmentVariables in JobTrack/Properties/launchSettings.json. SQLite creates JobTrack.db in the project directory. Each provider stores independent data.

To target another SQL Server, set the environment variables `DatabaseProvider=SqlServer` and `ConnectionStrings__SqlServer` with a connection string for a dedicated database. Keep credentials outside source control. The configured identity must be able to create the database or tables. Startup uses EnsureCreated for initial setup only. Back up your data before schema changes and plan migrations for existing tables.

This is a single-user local app without authentication. Keep it on localhost. Personal records stay in your database and are excluded from Git by default.
