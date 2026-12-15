using System.Globalization;
using Avro.File;
using Avro.Generic;

namespace JobTracker.Application.Import;

public static class AvroTableReader
{
    public static List<List<List<string>>> ReadAll(Stream stream)
    {
        using var reader = DataFileReader<GenericRecord>.OpenReader(stream);
        var records = new List<GenericRecord>();
        while (reader.HasNext())
        {
            records.Add(reader.Next());
        }

        var tables = new List<List<List<string>>>();
        if (records.Count == 0)
        {
            return tables;
        }

        var headers = records[0].Schema.Fields.Select(f => f.Name).ToList();
        var table = new List<List<string>> { headers };
        foreach (var record in records)
        {
            table.Add(headers.Select(header => ValueToString(record[header])).ToList());
        }

        tables.Add(table);
        return tables;
    }

    internal static string ValueToString(object? value)
    {
        return value switch
        {
            null => string.Empty,
            string text => text,
            byte[] bytes => System.Text.Encoding.UTF8.GetString(bytes),
            DateTimeOffset offset => offset.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
            DateTime dateTime => dateTime.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
            IFormattable formattable => formattable.ToString(null, CultureInfo.InvariantCulture),
            _ => value.ToString() ?? string.Empty
        };
    }
}
