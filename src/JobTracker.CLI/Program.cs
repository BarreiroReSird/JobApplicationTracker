using JobTracker.Application.Import;
using JobTracker.Application.Services;
using JobTracker.Domain.Enums;
using JobTracker.Infrastructure;
using JobTracker.Infrastructure.Data;
using JobTracker.Infrastructure.Repositories;
using Microsoft.EntityFrameworkCore;
using System.Text.Json;

var dbPath = Environment.GetEnvironmentVariable("JOBTRACKER_DB")
    ?? DataPaths.File("jobtracker.db");

var options = new DbContextOptionsBuilder<AppDbContext>()
    .UseSqlite($"Data Source={dbPath}")
    .Options;

await using var context = new AppDbContext(options);
await context.Database.EnsureCreatedAsync();
DatabaseSchema.EnsureCurrentColumns(context);
DatabaseSchema.EnsureCompanies(context);
CompanyBackfill.Backfill(context);

var repository = new JobApplicationRepository(context);
var service = new JobApplicationService(repository);

if (args.Length == 0)
{
    PrintUsage();
    return;
}

var command = args[0].ToLowerInvariant();
switch (command)
{
    case "list":
        await ListApplications(service);
        break;
    case "add":
        await AddApplication(service, args.Skip(1).ToArray());
        break;
    case "import":
        await ImportApplications(service, args.Skip(1).ToArray());
        break;
    case "export":
        await ExportApplications(service, args.Skip(1).ToArray());
        break;
    case "stats":
        await ShowStats(service);
        break;
    case "status":
        await UpdateStatus(service, args.Skip(1).ToArray());
        break;
    case "ghosts":
        await ListGhosts(service, args.Skip(1).ToArray());
        break;
    default:
        PrintUsage();
        break;
}

static void PrintUsage()
{
    Console.WriteLine("JobTracker CLI");
    Console.WriteLine();
    Console.WriteLine("Usage:");
    Console.WriteLine("  list                                    List all applications");
    Console.WriteLine("  add <company> <role> [workmodel] [location] [source]");
    Console.WriteLine("  status <id> <status>                     Update the status of an application");
    Console.WriteLine("  ghosts [days]                            List possible ghosts (default: GhostInactiveDays from settings)");
    Console.WriteLine("  import <file-or-folder>                   Import applications from a file or folder");
    Console.WriteLine("  export <file>                            Export applications (format by extension: csv, tsv, json, ndjson, xml, sql, xlsx, parquet, avro, bson, md)");
    Console.WriteLine("  stats                                   Show application statistics");
    Console.WriteLine();
    Console.WriteLine("Database path: set JOBTRACKER_DB or use local/private-data/jobtracker.db.");
    Console.WriteLine("Work models: Remote, OnSite, Hybrid");
    Console.WriteLine("Statuses: Applied, Interview, Rejected, Ghosted");
}

static async Task ListApplications(JobApplicationService service)
{
    var apps = await service.GetApplicationsAsync();
    if (apps.Count == 0)
    {
        Console.WriteLine("No applications found.");
        return;
    }

    foreach (var app in apps.OrderBy(a => a.CompanyName).ThenBy(a => a.RoleTitle))
    {
        Console.WriteLine($"{app.CompanyName} - {app.RoleTitle} ({app.CurrentStatus}) [{app.AppliedAt:yyyy-MM-dd}]");
    }

    Console.WriteLine($"\n{apps.Count} application(s).");
}

static async Task AddApplication(JobApplicationService service, string[] args)
{
    if (args.Length < 2)
    {
        Console.WriteLine("Usage: add <company> <role> [workmodel] [location] [source]");
        return;
    }

    if (!Enum.TryParse<WorkModel>(args.Length > 2 ? args[2] : "Hybrid", ignoreCase: true, out var workModel))
    {
        Console.WriteLine("Error: work model must be Remote, OnSite or Hybrid.");
        return;
    }

    try
    {
        await service.AddApplicationAsync(
            args[0],
            args[1],
            workModel,
            location: args.Length > 3 ? args[3] : string.Empty,
            source: args.Length > 4 ? args[4] : string.Empty);
        Console.WriteLine("Application added.");
    }
    catch (ArgumentException ex)
    {
        Console.WriteLine($"Error: {ex.Message}");
    }
}

static async Task ImportApplications(JobApplicationService service, string[] args)
{
    if (args.Length < 1 || (!File.Exists(args[0]) && !Directory.Exists(args[0])))
    {
        Console.WriteLine("Usage: import <file-or-folder>");
        return;
    }

    List<JobTracker.Application.Models.ImportedApplication> items;
    try
    {
        items = ApplicationFileImporter.Import(args[0]);
    }
    catch (Exception ex)
    {
        Console.WriteLine($"Error: {ex.Message}");
        return;
    }

    if (items.Count == 0)
    {
        Console.WriteLine("No valid applications found in the file.");
        return;
    }

    var result = await service.ImportApplicationsAsync(items);
    Console.WriteLine($"Imported {result.Imported} application(s). {result.Duplicates} duplicate(s), {result.Invalid} invalid row(s) skipped.");
}

static async Task ExportApplications(JobApplicationService service, string[] args)
{
    if (args.Length < 1)
    {
        Console.WriteLine("Usage: export <file>");
        return;
    }

    var apps = await service.GetApplicationsAsync();
    try
    {
        var extension = Path.GetExtension(args[0]);
        var bytes = ApplicationFileExporter.Export(apps, extension);
        await File.WriteAllBytesAsync(args[0], bytes);
        Console.WriteLine($"Exported {apps.Count} application(s) to {args[0]}.");
    }
    catch (Exception ex)
    {
        Console.WriteLine($"Error: {ex.Message}");
    }
}

static async Task UpdateStatus(JobApplicationService service, string[] args)
{
    if (args.Length < 2 ||
        !int.TryParse(args[0], out var id) ||
        !Enum.TryParse<ApplicationStatus>(args[1], ignoreCase: true, out var status))
    {
        Console.WriteLine("Usage: status <id> <status>");
        Console.WriteLine("Statuses: Applied, Interview, Rejected, Ghosted");
        return;
    }

    var apps = await service.GetApplicationsAsync();
    var app = apps.FirstOrDefault(a => a.Id == id);
    if (app == null)
    {
        Console.WriteLine($"Error: application {id} was not found.");
        return;
    }

    try
    {
        await service.UpdateStatusAsync(id, status, "Status updated from the CLI");
        Console.WriteLine($"{app.CompanyName} - {app.RoleTitle}: {status}.");
    }
    catch (Exception ex) when (ex is ArgumentException or InvalidOperationException)
    {
        Console.WriteLine($"Error: {ex.Message}");
    }
}

static async Task ListGhosts(JobApplicationService service, string[] args)
{
    var days = DefaultGhostDays();
    if (args.Length > 0 && (!int.TryParse(args[0], out days) || days <= 0))
    {
        Console.WriteLine("Usage: ghosts [days]");
        return;
    }

    var ghosts = await service.GetPossibleGhostsAsync(days);
    if (ghosts.Count == 0)
    {
        Console.WriteLine("No possible ghosts found.");
        return;
    }

    foreach (var app in ghosts)
    {
        var inactiveDays = (int)(DateTimeOffset.UtcNow - app.LastUpdatedAt).TotalDays;
        Console.WriteLine($"{app.Id}. {app.CompanyName} - {app.RoleTitle} ({inactiveDays} days without update)");
    }

    Console.WriteLine($"\n{ghosts.Count} possible ghost(s).");
}

static int DefaultGhostDays()
{
    const int fallback = 60;
    try
    {
        var path = DataPaths.File("settings.json");
        if (!File.Exists(path))
        {
            return fallback;
        }

        using var doc = JsonDocument.Parse(File.ReadAllText(path));
        if (doc.RootElement.TryGetProperty("GhostInactiveDays", out var days)
            && days.TryGetInt32(out var value)
            && value > 0)
        {
            return value;
        }
    }
    catch
    {
        // A missing or broken settings file must not break the CLI.
    }

    return fallback;
}

static async Task ShowStats(JobApplicationService service)
{
    var stats = await service.GetStatisticsAsync();
    Console.WriteLine($"Total applications: {stats.TotalApplications}");
    Console.WriteLine($"Response rate: {stats.ResponseRate}%");
    Console.WriteLine($"Interview rate: {stats.InterviewRate}%");
    Console.WriteLine($"Ghost rate: {stats.GhostRate}%");
    Console.WriteLine($"Hired: {stats.HiredCount}");
    Console.WriteLine($"Average response days: {stats.AverageResponseDays}");
    Console.WriteLine($"Average interview days: {stats.AverageInterviewDays}");
    Console.WriteLine($"Average rejection days: {stats.AverageRejectionDays}");
}
