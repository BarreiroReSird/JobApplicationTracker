using System.Text.Json;

namespace JobTracker.Application.Import;

public static class JsonTableReader
{
    public static List<List<List<string>>> ReadAll(string text, bool ndjson)
    {
        var tables = new List<List<List<string>>>();

        if (ndjson)
        {
            var rows = new List<Dictionary<string, string>>();
            foreach (var line in text.Split('\n'))
            {
                var trimmed = line.Trim();
                if (trimmed.Length == 0)
                {
                    continue;
                }

                using var document = JsonDocument.Parse(trimmed);
                rows.Add(ReadRecord(document.RootElement));
            }

            AddTable(tables, rows);
            return tables;
        }

        using (var document = JsonDocument.Parse(text))
        {
            var root = document.RootElement;
            if (root.ValueKind == JsonValueKind.Array)
            {
                var rows = root.EnumerateArray()
                    .Where(e => e.ValueKind == JsonValueKind.Object)
                    .Select(ReadRecord)
                    .ToList();
                AddTable(tables, rows);
                return tables;
            }

            if (root.ValueKind == JsonValueKind.Object)
            {
                foreach (var property in root.EnumerateObject())
                {
                    if (property.Value.ValueKind == JsonValueKind.Array)
                    {
                        var rows = property.Value.EnumerateArray()
                            .Where(e => e.ValueKind == JsonValueKind.Object)
                            .Select(ReadRecord)
                            .ToList();
                        AddTable(tables, rows);
                    }
                }

                if (tables.Count == 0)
                {
                    AddTable(tables, new List<Dictionary<string, string>> { ReadRecord(root) });
                }
            }
        }

        return tables;
    }

    private static Dictionary<string, string> ReadRecord(JsonElement element)
    {
        var record = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (var property in element.EnumerateObject())
        {
            record[property.Name] = ElementToString(property.Value);
        }

        return record;
    }

    private static string ElementToString(JsonElement element)
    {
        return element.ValueKind switch
        {
            JsonValueKind.String => element.GetString() ?? string.Empty,
            JsonValueKind.Number => element.GetRawText(),
            JsonValueKind.True => "True",
            JsonValueKind.False => "False",
            JsonValueKind.Null => string.Empty,
            JsonValueKind.Object or JsonValueKind.Array => element.GetRawText(),
            _ => string.Empty
        };
    }

    private static void AddTable(List<List<List<string>>> tables, List<Dictionary<string, string>> rows)
    {
        if (rows.Count == 0)
        {
            return;
        }

        var headers = new List<string>();
        var seen = new HashSet<string>(StringComparer.Ordinal);
        foreach (var row in rows)
        {
            foreach (var key in row.Keys)
            {
                if (seen.Add(key))
                {
                    headers.Add(key);
                }
            }
        }

        var table = new List<List<string>> { headers };
        foreach (var row in rows)
        {
            table.Add(headers.Select(h => row.TryGetValue(h, out var value) ? value : string.Empty).ToList());
        }

        tables.Add(table);
    }
}
