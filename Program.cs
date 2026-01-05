using Microsoft.EntityFrameworkCore;
using Inventory_Management.Data;
using Inventory_Management.Pages;
using Microsoft.Extensions.DependencyInjection.Extensions;
using OfficeOpenXml;


ExcelPackage.LicenseContext = LicenseContext.NonCommercial;
var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddRazorPages();

// Add SQL Server Database Context
builder.Services.AddDbContext<ApplicationDbContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection")));

// Add Background Task Queue
//builder.Services.AddSingleton<IBackgroundTaskQueue, BackgroundTaskQueue>();
//builder.Services.AddHostedService<QueuedHostedService>();
//builder.Services.AddHostedService<ScheduledBackupService>();

// Add Database Backup Service
//builder.Services.AddScoped<DatabaseBackupService>();

// Add Session support
builder.Services.AddSession(options =>
{
    options.IdleTimeout = TimeSpan.FromMinutes(30);
    options.Cookie.HttpOnly = true;
    options.Cookie.IsEssential = true;
});

builder.Services.AddHttpContextAccessor();

var app = builder.Build();

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseStaticFiles();

app.UseRouting();

app.UseAuthorization();

app.UseSession();

app.MapRazorPages();

// Create AppData directory if it doesn't exist
var appDataPath = Path.Combine(Directory.GetCurrentDirectory(), "AppData");
if (!Directory.Exists(appDataPath))
{
    Directory.CreateDirectory(appDataPath);
}

// Create DatabaseBackups directory if it doesn't exist
var backupPath = Path.Combine(Directory.GetCurrentDirectory(), "DatabaseBackups");
if (!Directory.Exists(backupPath))
{
    Directory.CreateDirectory(backupPath);
}

// Create Metadata directory if it doesn't exist
var metadataPath = Path.Combine(backupPath, "Metadata");
if (!Directory.Exists(metadataPath))
{
    Directory.CreateDirectory(metadataPath);
}

app.Run();