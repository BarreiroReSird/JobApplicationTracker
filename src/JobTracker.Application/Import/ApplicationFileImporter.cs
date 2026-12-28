using JobTracker.Application.Models;

namespace JobTracker.Application.Import;

public static class ApplicationFileImporter
{
    public static List<ImportedApplication> Import(string filePath)
    {
        if (Directory.Exists(filePath))
        {
            return ImportDirectory(filePath);
        }

        using var stream = File.OpenRead(filePath);
        return Import(stream, filePath);
    }

    public static List<ImportedApplication> Import(Stream stream, string fileName)
    {
        var extension = Path.GetExtension(fileName);
        List<List<List<string>>> tables;

        using (var memory = new MemoryStream())
        {
            stream.CopyTo(memory);
            memory.Position = 0;
            tables = TabularFileReader.ReadAll(memory, extension);
        }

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

    private static List<ImportedApplication> ImportDirectory(string directory)
    {
        var items = new List<ImportedApplication>();
        var files = Directory.EnumerateFiles(directory, "*", SearchOption.AllDirectories)
            .Where(path => TabularFileReader.SupportedExtensions.Contains(
                Path.GetExtension(path), StringComparer.OrdinalIgnoreCase))
            .OrderBy(path => path, StringComparer.OrdinalIgnoreCase);

        foreach (var file in files)
        {
            try
            {
                items.AddRange(Import(file));
            }
            catch (Exception)
            {
                // Skip files that cannot be read; keep the ones that work.
            }
        }

        return items;
    }
}
