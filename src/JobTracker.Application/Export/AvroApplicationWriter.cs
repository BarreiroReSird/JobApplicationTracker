using System.Text.Json;
using Avro;
using Avro.File;
using Avro.Generic;
using JobTracker.Application.Services;
using JobTracker.Domain.Entities;

namespace JobTracker.Application.Export;

public static class AvroApplicationWriter
{
    public static byte[] Write(IEnumerable<JobApplication> apps)
    {
        var fields = ExportService.ApplicationFields;
        var schemaJson = JsonSerializer.Serialize(new
        {
            type = "record",
            name = "JobApplication",
            fields = fields.Select(field => new { name = field, type = "string" })
        });

        var schema = (RecordSchema)Schema.Parse(schemaJson);
        using var stream = new MemoryStream();
        using (var writer = DataFileWriter<GenericRecord>.OpenWriter(
                   new GenericDatumWriter<GenericRecord>(schema), stream))
        {
            foreach (var app in apps)
            {
                var record = new GenericRecord(schema);
                var values = ExportService.ApplicationRow(app);
                for (var i = 0; i < fields.Length; i++)
                {
                    record.Add(fields[i], values[i]);
                }

                writer.Append(record);
            }
        }

        return stream.ToArray();
    }
}
