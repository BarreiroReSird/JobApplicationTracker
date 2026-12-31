using System.IO;

namespace JobTracker.Desktop;

internal static class ErrorLog
{
    private const long MaxBytes = 512 * 1024;

    public static void Write(string content)
    {
        try
        {
            var path = AppPaths.DataFile("error.log");
            if (File.Exists(path) && new FileInfo(path).Length > MaxBytes)
            {
                var archive = AppPaths.DataFile($"error-{DateTime.Now:yyyyMMdd-HHmmss}.log");
                File.Move(path, archive, overwrite: true);
            }

            File.AppendAllText(path, $"[{DateTime.Now:yyyy-MM-dd HH:mm:ss}] {content}{Environment.NewLine}");
        }
        catch
        {
            // Logging must never crash the app.
        }
    }
}
