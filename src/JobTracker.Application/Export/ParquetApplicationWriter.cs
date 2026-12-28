using JobTracker.Application.Services;
using JobTracker.Domain.Entities;
using Parquet;
using Parquet.Schema;

namespace JobTracker.Application.Export;

public static class ParquetApplicationWriter
{
    public static byte[] Write(IEnumerable<JobApplication> apps)
    {
        return WriteAsync(apps).GetAwaiter().GetResult();
    }

    private static async Task<byte[]> WriteAsync(IEnumerable<JobApplication> apps)
    {
        var fields = ExportService.ApplicationFields;
        var schema = new ParquetSchema(fields
            .Select(name => (Field)new DataField<string>(name))
            .ToArray());

        var rows = apps.Select(ExportService.ApplicationRow).ToList();
        var columns = fields
            .Select((_, columnIndex) => rows.Select(row => row[columnIndex]).ToArray())
            .ToList();

        using var stream = new MemoryStream();
        await using (var writer = await ParquetWriter.CreateAsync(schema, stream))
        {
            using (var rowGroup = writer.CreateRowGroup())
            {
                for (var i = 0; i < fields.Length; i++)
                {
                    var dataField = (DataField)schema.Fields[i];
                    await rowGroup.WriteAsync(dataField, columns[i], null);
                }

                rowGroup.CompleteValidate();
            }
        }

        return stream.ToArray();
    }
}
