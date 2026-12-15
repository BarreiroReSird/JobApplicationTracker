using System.Text;
using JobTracker.Application.Export;
using JobTracker.Application.Services;
using JobTracker.Domain.Entities;

namespace JobTracker.Application.Services;

public static class ApplicationFileExporter
{
    public static readonly string[] SupportedExtensions =
    {
        ".csv", ".tsv", ".json", ".ndjson", ".xml", ".sql",
        ".xlsx", ".parquet", ".avro", ".bson", ".md"
    };

    public static byte[] Export(IEnumerable<JobApplication> apps, string extension)
    {
        var items = apps.ToList();
        return extension.ToLowerInvariant() switch
        {
            ".csv" => Encoding.UTF8.GetBytes(ExportService.ApplicationsToCsv(items)),
            ".tsv" => Encoding.UTF8.GetBytes(ExportService.ApplicationsToTsv(items)),
            ".md" => Encoding.UTF8.GetBytes(ExportService.ApplicationsToMarkdown(items)),
            ".json" => Encoding.UTF8.GetBytes(JsonApplicationWriter.Write(items, ndjson: false)),
            ".ndjson" => Encoding.UTF8.GetBytes(JsonApplicationWriter.Write(items, ndjson: true)),
            ".xml" => Encoding.UTF8.GetBytes(XmlApplicationWriter.Write(items)),
            ".sql" => Encoding.UTF8.GetBytes(SqlApplicationWriter.Write(items)),
            ".xlsx" => XlsxApplicationWriter.Write(items),
            ".parquet" => ParquetApplicationWriter.Write(items),
            ".avro" => AvroApplicationWriter.Write(items),
            ".bson" => BsonApplicationWriter.Write(items),
            _ => throw new NotSupportedException($"Formato de exportação não suportado: {extension}")
        };
    }

    public static string GetFilter()
    {
        return "Todos os formatos suportados|" + string.Join(";", SupportedExtensions.Select(e => "*" + e)) + "|" +
               "CSV (*.csv)|*.csv|TSV (*.tsv)|*.tsv|JSON (*.json)|*.json|NDJSON (*.ndjson)|*.ndjson|" +
               "XML (*.xml)|*.xml|SQL (*.sql)|*.sql|Excel (*.xlsx)|*.xlsx|Parquet (*.parquet)|*.parquet|" +
               "Avro (*.avro)|*.avro|BSON (*.bson)|*.bson|Markdown (*.md)|*.md";
    }
}
