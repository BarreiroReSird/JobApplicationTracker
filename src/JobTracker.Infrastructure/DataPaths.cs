using System.IO;

namespace JobTracker.Infrastructure;

public static class DataPaths
{
    private static readonly string DataDirectory = FindDataDirectory();

    public static string File(string fileName)
    {
        Directory.CreateDirectory(DataDirectory);
        return Path.Combine(DataDirectory, fileName);
    }

    private static string FindDataDirectory()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir != null)
        {
            var localDir = Path.Combine(dir.FullName, "local");
            if (Directory.Exists(localDir))
            {
                return Path.Combine(localDir, "private-data");
            }

            dir = dir.Parent;
        }

        return AppContext.BaseDirectory;
    }
}
