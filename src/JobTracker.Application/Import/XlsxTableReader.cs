using System.Globalization;
using ClosedXML.Excel;

namespace JobTracker.Application.Import;

public static class XlsxTableReader
{
    public static List<List<List<string>>> ReadAll(Stream stream)
    {
        using var workbook = new XLWorkbook(stream);
        var tables = new List<List<List<string>>>();

        foreach (var sheet in workbook.Worksheets)
        {
            tables.Add(ReadWorksheet(sheet));
        }

        return tables;
    }

    private static List<List<string>> ReadWorksheet(IXLWorksheet sheet)
    {
        var range = sheet.RangeUsed();
        if (range == null)
        {
            return new List<List<string>>();
        }

        var firstRow = range.FirstRow().RowNumber();
        var lastRow = range.LastRow().RowNumber();
        var firstColumn = range.FirstColumn().ColumnNumber();
        var lastColumn = range.LastColumn().ColumnNumber();

        var rows = new List<List<string>>();
        for (var rowNumber = firstRow; rowNumber <= lastRow; rowNumber++)
        {
            var cells = new List<string>(lastColumn - firstColumn + 1);
            for (var columnNumber = firstColumn; columnNumber <= lastColumn; columnNumber++)
            {
                cells.Add(ReadCell(sheet.Cell(rowNumber, columnNumber)));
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

        return rows;
    }

    private static string ReadCell(IXLCell cell)
    {
        if (cell.IsEmpty())
        {
            return string.Empty;
        }

        if (cell.DataType == XLDataType.DateTime)
        {
            return cell.GetDateTime().ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
        }

        if (cell.DataType == XLDataType.Boolean)
        {
            return cell.GetBoolean().ToString(CultureInfo.InvariantCulture);
        }

        return cell.GetFormattedString().Trim();
    }
}
