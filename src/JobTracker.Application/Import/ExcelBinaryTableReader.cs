using System.Globalization;
using System.Text;
using ExcelDataReader;

namespace JobTracker.Application.Import;

public static class ExcelBinaryTableReader
{
    static ExcelBinaryTableReader()
    {
        Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);
    }

    public static List<List<List<string>>> ReadAll(Stream stream)
    {
        var tables = new List<List<List<string>>>();
        using var reader = ExcelReaderFactory.CreateReader(stream);

        do
        {
            var rows = new List<List<string>>();
            while (reader.Read())
            {
                var cells = new List<string>(reader.FieldCount);
                for (var i = 0; i < reader.FieldCount; i++)
                {
                    cells.Add(ReadValue(reader.GetValue(i)));
                }

                while (cells.Count > 0 && cells[^1].Length == 0)
                {
                    cells.RemoveAt(cells.Count - 1);
                }

                if (cells.Count > 0)
                {
                    rows.Add(cells);
                }
            }

            if (rows.Count > 0)
            {
                tables.Add(rows);
            }
        }
        while (reader.NextResult());

        return tables;
    }

    private static string ReadValue(object? value)
    {
        return value switch
        {
            null => string.Empty,
            DateTime dateTime => dateTime.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
            bool flag => flag ? "True" : "False",
            double number => number.ToString(CultureInfo.InvariantCulture),
            float number => number.ToString(CultureInfo.InvariantCulture),
            decimal number => number.ToString(CultureInfo.InvariantCulture),
            IFormattable formattable => formattable.ToString(null, CultureInfo.InvariantCulture),
            _ => value.ToString()?.Trim() ?? string.Empty
        };
    }
}
