using ClosedXML.Excel;
using JobTracker.Application.Services;
using JobTracker.Domain.Entities;

namespace JobTracker.Application.Export;

public static class XlsxApplicationWriter
{
    public static byte[] Write(IEnumerable<JobApplication> apps)
    {
        using var workbook = new XLWorkbook();
        var sheet = workbook.Worksheets.Add("Applications");

        for (var column = 0; column < ExportService.ApplicationFields.Length; column++)
        {
            var cell = sheet.Cell(1, column + 1);
            cell.Value = ExportService.ApplicationFields[column];
            cell.Style.Font.Bold = true;
        }

        var rowIndex = 2;
        foreach (var app in apps)
        {
            var values = ExportService.ApplicationRow(app);
            for (var column = 0; column < values.Length; column++)
            {
                sheet.Cell(rowIndex, column + 1).Value = values[column];
            }

            rowIndex++;
        }

        sheet.Columns().AdjustToContents();

        using var stream = new MemoryStream();
        workbook.SaveAs(stream);
        return stream.ToArray();
    }
}
