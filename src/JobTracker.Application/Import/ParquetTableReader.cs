using Parquet;
using Parquet.Schema;

namespace JobTracker.Application.Import;

public static class ParquetTableReader
{
    public static List<List<List<string>>> ReadAll(Stream stream)
    {
        return ReadAllAsync(stream).GetAwaiter().GetResult();
    }

    private static async Task<List<List<List<string>>>> ReadAllAsync(Stream stream)
    {
        var tables = new List<List<List<string>>>();
        await using var reader = await ParquetReader.CreateAsync(stream);

        var fields = reader.Schema.Fields.OfType<DataField>().ToList();
        if (fields.Count == 0)
        {
            return tables;
        }

        for (var groupIndex = 0; groupIndex < reader.RowGroupCount; groupIndex++)
        {
            using var rowGroup = reader.OpenRowGroupReader(groupIndex);
            var rowCount = rowGroup.RowCount;
            if (rowCount <= 0)
            {
                continue;
            }

            var columns = new List<string?[]>(fields.Count);
            foreach (var field in fields)
            {
                var values = new string?[rowCount];
                await rowGroup.ReadAsync(field, new Memory<string?>(values));
                columns.Add(values);
            }

            var table = new List<List<string>> { fields.Select(f => f.Name).ToList() };
            for (var row = 0; row < rowCount; row++)
            {
                table.Add(columns.Select(column => column[row] ?? string.Empty).ToList());
            }

            tables.Add(table);
        }

        return tables;
    }
}
