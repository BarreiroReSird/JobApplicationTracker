using System.IO.Compression;

namespace JobTracker.Application.Import;

public static class ArchiveTableReader
{
    private const int MaxDepth = 3;

    public static List<List<List<string>>> ReadAll(Stream stream, int depth = 0)
    {
        var tables = new List<List<List<string>>>();
        if (depth >= MaxDepth)
        {
            return tables;
        }

        using var archive = new ZipArchive(stream, ZipArchiveMode.Read, leaveOpen: true);
        foreach (var entry in archive.Entries)
        {
            if (entry.FullName.EndsWith('/'))
            {
                continue;
            }

            var extension = Path.GetExtension(entry.FullName);
            if (extension.Length == 0)
            {
                continue;
            }

            try
            {
                using var entryStream = entry.Open();
                using var memory = new MemoryStream();
                entryStream.CopyTo(memory);
                memory.Position = 0;
                tables.AddRange(TabularFileReader.ReadAll(memory, extension, depth + 1));
            }
            catch (Exception)
            {
                // Skip entries that cannot be read as a supported format.
            }
        }

        return tables;
    }
}
