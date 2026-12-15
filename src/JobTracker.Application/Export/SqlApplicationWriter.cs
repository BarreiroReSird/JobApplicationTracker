using System.Text;
using JobTracker.Application.Services;
using JobTracker.Domain.Entities;

namespace JobTracker.Application.Export;

public static class SqlApplicationWriter
{
    public static string Write(IEnumerable<JobApplication> apps)
    {
        var builder = new StringBuilder();
        var fields = ExportService.ApplicationFields;

        builder.Append("CREATE TABLE IF NOT EXISTS \"JobApplications\" (");
        builder.Append(string.Join(", ", fields.Select(f => $"\"{f}\" TEXT")));
        builder.AppendLine(");");
        builder.AppendLine();

        foreach (var app in apps)
        {
            var values = ExportService.ApplicationRow(app);
            builder.Append("INSERT INTO \"JobApplications\" (");
            builder.Append(string.Join(", ", fields.Select(f => $"\"{f}\"")));
            builder.Append(") VALUES (");
            builder.Append(string.Join(", ", values.Select(EscapeSql)));
            builder.AppendLine(");");
        }

        return builder.ToString();
    }

    private static string EscapeSql(string? value)
    {
        return $"'{(value ?? string.Empty).Replace("'", "''")}'";
    }
}
