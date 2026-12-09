using System.IO;

namespace JobTracker.Desktop;

public static class AppPaths
{
    public static string DataFile(string fileName) => Path.Combine(AppContext.BaseDirectory, fileName);
}
