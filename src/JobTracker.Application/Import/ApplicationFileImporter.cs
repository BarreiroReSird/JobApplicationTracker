using JobTracker.Application.Models;

namespace JobTracker.Application.Import;

public static class ApplicationFileImporter
{
    public static List<ImportedApplication> Import(string filePath)
    {
        using var stream = File.OpenRead(filePath);
        return Import(stream, filePath);
    }

    public static List<ImportedApplication> Import(Stream stream, string fileName)
    {
        var extension = Path.GetExtension(fileName);
        var tables = TabularFileReader.ReadAll(stream, extension);

        var best = new List<ImportedApplication>();
        foreach (var rows in tables)
        {
            var items = ApplicationTableImporter.Parse(rows);
            if (items.Count > best.Count)
            {
                best = items;
            }
        }

        return best;
    }
}
