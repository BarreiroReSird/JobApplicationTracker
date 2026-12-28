using System.Text.Json;

namespace JobTracker.Application.Import;

public static class TabularFileReader
{
    public static readonly string[] SupportedExtensions =
    {
        ".csv", ".tsv", ".json", ".ndjson", ".jsonl", ".xml", ".sql", ".dump",
        ".xlsx", ".xls", ".xlsm", ".ods", ".html", ".htm", ".pdf",
        ".parquet", ".parq", ".avro", ".bson", ".zip", ".bacpac",
        ".bak", ".db", ".sqlite", ".sqlite3"
    };

    public static List<List<List<string>>> ReadAll(Stream stream, string extension)
    {
        return ReadAll(stream, extension, 0);
    }

    public static List<List<List<string>>> ReadAll(Stream stream, string extension, int depth)
    {
        if (stream.CanSeek)
        {
            stream.Position = 0;
        }

        switch (extension.ToLowerInvariant())
        {
            case ".csv":
                return new List<List<List<string>>> { DelimitedTextParser.Parse(ReadText(stream), ',') };
            case ".tsv":
                return new List<List<List<string>>> { DelimitedTextParser.Parse(ReadText(stream), '\t') };
            case ".json":
                return JsonTableReader.ReadAll(ReadText(stream), ndjson: false);
            case ".ndjson":
            case ".jsonl":
                return JsonTableReader.ReadAll(ReadText(stream), ndjson: true);
            case ".xml":
                return XmlTableReader.ReadAll(ReadText(stream));
            case ".sql":
                return SqlDumpReader.ReadAll(ReadText(stream));
            case ".dump":
                return ReadDump(stream);
            case ".html":
            case ".htm":
                return HtmlTableReader.ReadAll(ReadText(stream));
            case ".xlsx":
                return XlsxTableReader.ReadAll(stream);
            case ".xls":
            case ".xlsm":
                return ExcelBinaryTableReader.ReadAll(stream);
            case ".ods":
                return OdsTableReader.ReadAll(stream);
            case ".pdf":
                return new List<List<List<string>>> { PdfTableReader.Read(stream) };
            case ".parquet":
            case ".parq":
                return ParquetTableReader.ReadAll(stream);
            case ".avro":
                return AvroTableReader.ReadAll(stream);
            case ".bson":
                return BsonTableReader.ReadAll(stream);
            case ".zip":
            case ".bacpac":
                return ArchiveTableReader.ReadAll(stream, depth);
            case ".bak":
            case ".db":
            case ".sqlite":
            case ".sqlite3":
                return SqliteTableReader.ReadAll(stream);
            default:
                return ReadByContent(stream, depth);
        }
    }

    private static List<List<List<string>>> ReadDump(Stream stream)
    {
        var header = Peek(stream, 8);
        if (header.Length >= 2 && header[0] == 'P' && header[1] == 'K')
        {
            return ArchiveTableReader.ReadAll(stream);
        }

        var text = ReadText(stream);
        if (text.StartsWith("PGDMP", StringComparison.Ordinal))
        {
            throw new NotSupportedException("Formato de dump PostgreSQL binário não suportado. Use um dump em texto (.sql).");
        }

        return SqlDumpReader.ReadAll(text);
    }

    private static List<List<List<string>>> ReadByContent(Stream stream, int depth)
    {
        var header = Peek(stream, 16);
        if (header.Length >= 4 && header[0] == 'P' && header[1] == 'A' && header[2] == 'R' && header[3] == '1')
        {
            return ParquetTableReader.ReadAll(stream);
        }

        if (header.Length >= 2 && header[0] == 'P' && header[1] == 'K')
        {
            return ArchiveTableReader.ReadAll(stream, depth);
        }

        if (header.Length >= 15 && header.AsSpan(0, 15).SequenceEqual("SQLite format 3"u8))
        {
            return SqliteTableReader.ReadAll(stream);
        }

        var offset = 0;
        while (offset < header.Length && header[offset] is (byte)' ' or (byte)'\t' or (byte)'\r' or (byte)'\n')
        {
            offset++;
        }

        if (header.Length - offset > 0 && header[offset] is (byte)'{' or (byte)'[')
        {
            try
            {
                return JsonTableReader.ReadAll(ReadText(stream), ndjson: false);
            }
            catch (JsonException)
            {
                // Not JSON after all.
            }
        }

        throw new NotSupportedException($"Formato de ficheiro não suportado.");
    }

    private static byte[] Peek(Stream stream, int count)
    {
        if (stream.CanSeek)
        {
            var position = stream.Position;
            var buffer = new byte[count];
            var read = stream.Read(buffer, 0, count);
            stream.Position = position;
            return buffer.AsSpan(0, read).ToArray();
        }

        var bytes = new byte[count];
        var readCount = stream.Read(bytes, 0, count);
        if (stream.CanSeek)
        {
            stream.Position -= readCount;
        }

        return bytes.AsSpan(0, readCount).ToArray();
    }

    private static string ReadText(Stream stream)
    {
        using var memory = new MemoryStream();
        stream.CopyTo(memory);
        return TextFileDecoder.Decode(memory.ToArray());
    }
}
