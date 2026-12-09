using System.IO.Compression;
using System.Xml.Linq;

namespace JobTracker.Application.Import;

public static class OdsTableReader
{
    private static readonly XNamespace Table = "urn:oasis:names:tc:opendocument:xmlns:table:1.0";
    private static readonly XNamespace Office = "urn:oasis:names:tc:opendocument:xmlns:office:1.0";
    private static readonly XNamespace Text = "urn:oasis:names:tc:opendocument:xmlns:text:1.0";

    public static List<List<List<string>>> ReadAll(Stream stream)
    {
        using var archive = new ZipArchive(stream, ZipArchiveMode.Read, leaveOpen: true);
        var entry = archive.GetEntry("content.xml");
        if (entry == null)
        {
            return new List<List<List<string>>>();
        }

        XDocument document;
        using (var entryStream = entry.Open())
        {
            document = XDocument.Load(entryStream);
        }

        var result = new List<List<List<string>>>();

        foreach (var table in document.Descendants(Table + "table"))
        {
            var rows = new List<List<string>>();

            foreach (var row in table.Descendants(Table + "table-row"))
            {
                var cells = new List<string>();

                foreach (var cell in row.Elements())
                {
                    if (cell.Name != Table + "table-cell" && cell.Name != Table + "covered-table-cell")
                    {
                        continue;
                    }

                    var repeat = 1;
                    var repeatAttribute = (string?)cell.Attribute(Table + "number-columns-repeated");
                    if (int.TryParse(repeatAttribute, out var parsedRepeat))
                    {
                        repeat = Math.Clamp(parsedRepeat, 1, 100);
                    }

                    var value = ReadCell(cell);
                    for (var i = 0; i < repeat; i++)
                    {
                        cells.Add(value);
                    }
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
                result.Add(rows);
            }
        }

        return result;
    }

    private static string ReadCell(XElement cell)
    {
        var dateValue = (string?)cell.Attribute(Office + "date-value");
        if (!string.IsNullOrWhiteSpace(dateValue))
        {
            return dateValue.Length >= 10 ? dateValue[..10] : dateValue;
        }

        var paragraphs = cell
            .Descendants(Text + "p")
            .Select(p => p.Value.Trim())
            .Where(value => value.Length > 0);

        return string.Join(" ", paragraphs).Trim();
    }
}
