using System.Text.Json;
using JobTracker.Application.Services;
using JobTracker.Domain.Entities;

namespace JobTracker.Application.Export;

public static class JsonApplicationWriter
{
    public static string Write(IEnumerable<JobApplication> apps, bool ndjson)
    {
        var rows = apps.Select(app => ExportService.ApplicationFields
            .Zip(ExportService.ApplicationRow(app), (field, value) => new { field, value })
            .ToDictionary(pair => pair.field, pair => pair.value));

        if (ndjson)
        {
            var builder = new System.Text.StringBuilder();
            foreach (var row in rows)
            {
                builder.AppendLine(JsonSerializer.Serialize(row));
            }

            return builder.ToString();
        }

        return JsonSerializer.Serialize(rows, new JsonSerializerOptions { WriteIndented = true });
    }
}
