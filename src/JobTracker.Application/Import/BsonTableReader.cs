using System.Globalization;

namespace JobTracker.Application.Import;

public static class BsonTableReader
{
    public static List<List<List<string>>> ReadAll(Stream stream)
    {
        var documents = BsonCodec.ReadDocuments(stream);
        var tables = new List<List<List<string>>>();
        if (documents.Count == 0)
        {
            return tables;
        }

        var headers = new List<string>();
        var seen = new HashSet<string>(StringComparer.Ordinal);
        foreach (var document in documents)
        {
            foreach (var key in document.Keys)
            {
                if (seen.Add(key))
                {
                    headers.Add(key);
                }
            }
        }

        var table = new List<List<string>> { headers };
        foreach (var document in documents)
        {
            table.Add(headers.Select(header => document.TryGetValue(header, out var value)
                ? ValueToString(value)
                : string.Empty).ToList());
        }

        tables.Add(table);
        return tables;
    }

    private static string ValueToString(object? value)
    {
        return value switch
        {
            null => string.Empty,
            string text => text,
            byte[] bytes => System.Text.Encoding.UTF8.GetString(bytes),
            DateTimeOffset offset => offset.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
            DateTime dateTime => dateTime.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
            bool flag => flag ? "True" : "False",
            int number => number.ToString(CultureInfo.InvariantCulture),
            long number => number.ToString(CultureInfo.InvariantCulture),
            double number => number.ToString(CultureInfo.InvariantCulture),
            float number => number.ToString(CultureInfo.InvariantCulture),
            _ => value.ToString() ?? string.Empty
        };
    }
}
