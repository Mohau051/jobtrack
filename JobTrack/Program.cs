using JobTrack.Models;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddControllersWithViews(options =>
    options.Filters.Add<Microsoft.AspNetCore.Mvc.AutoValidateAntiforgeryTokenAttribute>());
var provider = builder.Configuration["DatabaseProvider"] ??
    (OperatingSystem.IsWindows() ? "SqlServer" : "Sqlite");
var connection = builder.Configuration.GetConnectionString(provider)
    ?? throw new InvalidOperationException($"Missing connection for {provider}.");
builder.Services.AddDbContext<TrackerContext>(options =>
{
    if (provider == "SqlServer") options.UseSqlServer(connection);
    else if (provider == "Sqlite") options.UseSqlite(connection);
    else throw new InvalidOperationException("Choose SqlServer or Sqlite.");
});

var app = builder.Build();
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<TrackerContext>();
    if (!await db.Database.EnsureCreatedAsync())
    {
        await FocusSession.UpgradeAsync(db);
        await Goals.UpgradeAsync(db);
    }
}

app.UseStaticFiles();
app.MapControllerRoute("default", "{controller=Applications}/{action=Index}/{id?}");
app.Run();
