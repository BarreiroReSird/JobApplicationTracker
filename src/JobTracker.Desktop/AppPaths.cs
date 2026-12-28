using JobTracker.Infrastructure;

namespace JobTracker.Desktop;

public static class AppPaths
{
    public static string DataFile(string fileName) => DataPaths.File(fileName);
}
