using System.Globalization;
using Microsoft.Data.Sqlite;

namespace JobTracker.Application.Import;

public static class SqliteTableReader
{
    public static List<List<List<string>>> ReadAll(string path)
    {
        return ReadAllInternal(path);
    }

    public static List<List<List<string>>> ReadAll(Stream stream)
    {
        var tempPath = Path.Combine(Path.GetTempPath(), $"jobtracker-import-{Guid.NewGuid():N}.db");
        try
        {
            using (var file = File.Create(tempPath))
            {
                stream.CopyTo(file);
            }

            return ReadAllInternal(tempPath);
        }
        finally
        {
            if (File.Exists(tempPath))
            {
                File.Delete(tempPath);
            }
        }
    }

    private static List<List<List<string>>> ReadAllInternal(string path)
    {
        var tables = new List<TableRows>();
        using var connection = new SqliteConnection($"Data Source={path};Mode=ReadOnly;Pooling=False");
        connection.Open();

        var tableNames = new List<string>();
        using (var command = connection.CreateCommand())
        {
            command.CommandText = "SELECT name FROM sqlite_master WHERE type = 'table' AND name NOT LIKE 'sqlite_%' ORDER BY name";
            using var reader = command.ExecuteReader();
            while (reader.Read())
            {
                tableNames.Add(reader.GetString(0));
            }
        }

        foreach (var tableName in tableNames)
        {
            using var command = connection.CreateCommand();
            command.CommandText = $"SELECT * FROM \"{tableName.Replace("\"", "\"\"")}\"";
            using var reader = command.ExecuteReader();
            var rows = new List<List<string>>();
            var headers = Enumerable.Range(0, reader.FieldCount)
                .Select(reader.GetName)
                .ToList();
            rows.Add(headers);

            while (reader.Read())
            {
                var row = new List<string>(reader.FieldCount);
                for (var i = 0; i < reader.FieldCount; i++)
                {
                    row.Add(ReadValue(reader.GetValue(i)));
                }

                rows.Add(row);
            }

            tables.Add(new TableRows(tableName, rows));
        }

        EnrichWithInterviews(connection, tables);
        return tables.Select(t => t.Rows).ToList();
    }

    private sealed class TableRows
    {
        public TableRows(string name, List<List<string>> rows)
        {
            Name = name;
            Rows = rows;
        }

        public string Name { get; }
        public List<List<string>> Rows { get; }
    }

    private static void EnrichWithInterviews(SqliteConnection connection, List<TableRows> tables)
    {
        var applications = tables.FirstOrDefault(t => t.Name.Equals("JobApplications", StringComparison.OrdinalIgnoreCase));
        var interviews = tables.FirstOrDefault(t => t.Name.Equals("Interviews", StringComparison.OrdinalIgnoreCase));
        if (applications == null || interviews == null ||
            applications.Rows.Count == 0 || interviews.Rows.Count == 0)
        {
            return;
        }

        var appHeaders = applications.Rows[0];
        var idIndex = appHeaders.FindIndex(h => h.Equals("Id", StringComparison.OrdinalIgnoreCase));
        if (idIndex < 0)
        {
            return;
        }

        var interviewHeaders = interviews.Rows[0];
        var appIdIndex = interviewHeaders.FindIndex(h => h.Equals("JobApplicationId", StringComparison.OrdinalIgnoreCase));
        var roundIndex = interviewHeaders.FindIndex(h => h.Equals("Round", StringComparison.OrdinalIgnoreCase));
        var dateIndex = interviewHeaders.FindIndex(h => h.Equals("Date", StringComparison.OrdinalIgnoreCase));
        if (appIdIndex < 0 || roundIndex < 0 || dateIndex < 0)
        {
            return;
        }

        var interviewColumns = new Dictionary<int, Dictionary<int, string>>();
        foreach (var row in interviews.Rows.Skip(1))
        {
            if (!int.TryParse(row[appIdIndex], out var appId) ||
                !int.TryParse(row[roundIndex], out var round) ||
                round < 1 || round > 5)
            {
                continue;
            }

            if (!interviewColumns.TryGetValue(appId, out var rounds))
            {
                rounds = new Dictionary<int, string>();
                interviewColumns[appId] = rounds;
            }

            rounds[round] = row[dateIndex];
        }

        for (var round = 1; round <= 5; round++)
        {
            var columnName = $"Interview{round}At";
            if (!appHeaders.Contains(columnName))
            {
                appHeaders.Add(columnName);
                foreach (var row in applications.Rows.Skip(1))
                {
                    row.Add(string.Empty);
                }
            }
        }

        var columnIndexes = Enumerable.Range(1, 5)
            .Select(round => (round, index: appHeaders.IndexOf($"Interview{round}At")))
            .ToList();

        foreach (var row in applications.Rows.Skip(1))
        {
            if (!int.TryParse(row[idIndex], out var appId) || !interviewColumns.TryGetValue(appId, out var rounds))
            {
                continue;
            }

            foreach (var (round, index) in columnIndexes)
            {
                if (rounds.TryGetValue(round, out var date))
                {
                    row[index] = date;
                }
            }
        }
    }

    private static string ReadValue(object? value)
    {
        return value switch
        {
            null => string.Empty,
            DateTime dateTime => dateTime.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
            DateTimeOffset offset => offset.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
            bool flag => flag ? "True" : "False",
            byte[] bytes => Convert.ToBase64String(bytes),
            IFormattable formattable => formattable.ToString(null, CultureInfo.InvariantCulture),
            _ => value.ToString() ?? string.Empty
        };
    }
}
