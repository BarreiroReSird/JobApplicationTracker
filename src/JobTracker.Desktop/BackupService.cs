using System.IO;
using JobTracker.Application.Services;
using Microsoft.Data.Sqlite;

namespace JobTracker.Desktop;

public static class BackupService
{
    public static async Task CreateBackupAsync(JobApplicationService service, int maxBackups, Action<string>? onError = null)
    {
        try
        {
            var apps = await service.GetApplicationsAsync();
            var csv = ExportService.ApplicationsToBackupCsv(apps);

            var dir = AppPaths.DataFile("backups");
            Directory.CreateDirectory(dir);

            var stamp = DateTime.Now.ToString("yyyyMMdd-HHmmss");
            var dbPath = AppPaths.DataFile("jobtracker.db");
            if (File.Exists(dbPath))
            {
                var sqlitePath = Path.Combine(dir, $"backup-{stamp}.db");
                var suffix = 1;
                while (File.Exists(sqlitePath))
                {
                    sqlitePath = Path.Combine(dir, $"backup-{stamp}-{suffix}.db");
                    suffix++;
                }

                await BackupSqliteAsync(dbPath, sqlitePath);
            }

            var csvPath = Path.Combine(dir, $"backup-{stamp}.csv");
            var csvSuffix = 1;
            while (File.Exists(csvPath))
            {
                csvPath = Path.Combine(dir, $"backup-{stamp}-{csvSuffix}.csv");
                csvSuffix++;
            }

            await File.WriteAllTextAsync(csvPath, csv);
            PruneOldBackups(dir, "backup-*.db", Math.Max(1, maxBackups));
            PruneOldBackups(dir, "backup-*.csv", Math.Max(1, maxBackups));
        }
        catch (Exception ex)
        {
            // Backups must never break the app.
            ErrorLog.Write($"Backup failed: {ex}");
            onError?.Invoke(ex.Message);
        }
    }

    public static void OpenBackupsFolder()
    {
        var dir = AppPaths.DataFile("backups");
        Directory.CreateDirectory(dir);
        System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo
        {
            FileName = dir,
            UseShellExecute = true
        });
    }

    private static async Task BackupSqliteAsync(string sourcePath, string destinationPath)
    {
        await using var source = new SqliteConnection($"Data Source=\"{sourcePath}\"");
        await source.OpenAsync();
        using var command = source.CreateCommand();
        command.CommandText = $"VACUUM INTO '{destinationPath.Replace("'", "''")}'";
        command.ExecuteNonQuery();
    }

    private static void PruneOldBackups(string dir, string pattern, int maxBackups)
    {
        var files = new DirectoryInfo(dir).GetFiles(pattern)
            .OrderBy(f => f.Name, StringComparer.Ordinal)
            .ToList();

        while (files.Count > maxBackups)
        {
            files[0].Delete();
            files.RemoveAt(0);
        }
    }
}
