using JobTracker.Application.Models;

namespace JobTracker.Application.Import;

public static class ApplicationFileImporter
{
    public static List<ImportedApplication> Import(string filePath)
    {
        return ImportWithIssues(filePath).Items;
    }

    public static (List<ImportedApplication> Items, List<SkippedFile> SkippedFiles) ImportWithIssues(string filePath)
    {
        if (Directory.Exists(filePath))
        {
            return ImportDirectory(filePath);
        }

        try
        {
            using var stream = File.OpenRead(filePath);
            return (Import(stream, fileName: filePath), new List<SkippedFile>());
        }
        catch (Exception ex)
        {
            return (new List<ImportedApplication>(), new List<SkippedFile>
            {
                new() { FileName = Path.GetFileName(filePath), Reason = ex.Message }
            });
        }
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

    private static (List<ImportedApplication> Items, List<SkippedFile> SkippedFiles) ImportDirectory(string directory)
    {
        var items = new List<ImportedApplication>();
        var skipped = new List<SkippedFile>();
        var files = Directory.EnumerateFiles(directory, "*", SearchOption.AllDirectories)
            .Where(path => TabularFileReader.SupportedExtensions.Contains(
                Path.GetExtension(path), StringComparer.OrdinalIgnoreCase))
            .OrderBy(path => path, StringComparer.OrdinalIgnoreCase);

        foreach (var file in files)
        {
            try
            {
                var (fileItems, fileSkipped) = ImportWithIssues(file);
                items.AddRange(fileItems);
                skipped.AddRange(fileSkipped);
            }
            catch (Exception ex)
            {
                // Skip files that cannot be read; keep the ones that work.
                skipped.Add(new SkippedFile
                {
                    FileName = Path.GetFileName(file),
                    Reason = ex.Message
                });
            }
        }

        return (items, skipped);
    }
}
