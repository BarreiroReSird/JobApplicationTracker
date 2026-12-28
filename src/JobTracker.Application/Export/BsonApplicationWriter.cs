using JobTracker.Application.Import;
using JobTracker.Application.Services;
using JobTracker.Domain.Entities;

namespace JobTracker.Application.Export;

public static class BsonApplicationWriter
{
    public static byte[] Write(IEnumerable<JobApplication> apps)
    {
        using var stream = new MemoryStream();
        foreach (var app in apps)
        {
            var values = ExportService.ApplicationRow(app);
            var fields = new Dictionary<string, string?>();
            for (var i = 0; i < ExportService.ApplicationFields.Length; i++)
            {
                fields[ExportService.ApplicationFields[i]] = values[i];
            }

            BsonCodec.WriteDocument(stream, fields);
        }

        return stream.ToArray();
    }
}
