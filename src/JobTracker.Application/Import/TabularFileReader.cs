using System.Text;

namespace JobTracker.Application.Import;

public static class TabularFileReader
{
    public static readonly string[] SupportedExtensions =
    {
        ".csv", ".tsv", ".xlsx", ".ods", ".html", ".htm", ".pdf"
    };

    public static List<List<List<string>>> ReadAll(Stream stream, string extension)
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
            case ".html":
            case ".htm":
                return HtmlTableReader.ReadAll(ReadText(stream));
            case ".xlsx":
                return XlsxTableReader.ReadAll(stream);
            case ".ods":
                return OdsTableReader.ReadAll(stream);
            case ".pdf":
                return new List<List<List<string>>> { PdfTableReader.Read(stream) };
            default:
                throw new NotSupportedException($"Formato de ficheiro não suportado: {extension}");
        }
    }

    private static string ReadText(Stream stream)
    {
        using var reader = new StreamReader(
            stream,
            Encoding.UTF8,
            detectEncodingFromByteOrderMarks: true,
            bufferSize: 4096,
            leaveOpen: true);

        return reader.ReadToEnd();
    }
}
