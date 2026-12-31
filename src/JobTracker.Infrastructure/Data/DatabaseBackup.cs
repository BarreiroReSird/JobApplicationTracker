using System.IO;

namespace JobTracker.Infrastructure.Data;

public static class DatabaseBackup
{
    public static void CopyFile(string sourcePath, string destinationDirectory)
    {
        try
        {
            if (!File.Exists(sourcePath))
            {
                return;
            }

            Directory.CreateDirectory(destinationDirectory);
            var stamp = DateTime.Now.ToString("yyyyMMdd-HHmmss");
            var destination = Path.Combine(destinationDirectory, $"backup-{stamp}.db");
            var suffix = 1;
            while (File.Exists(destination))
            {
                destination = Path.Combine(destinationDirectory, $"backup-{stamp}-{suffix}.db");
                suffix++;
            }

            File.Copy(sourcePath, destination);
        }
        catch
        {
            // A failed snapshot must never block startup or migrations.
        }
    }
}
