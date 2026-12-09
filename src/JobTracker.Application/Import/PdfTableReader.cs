using System.Text;
using UglyToad.PdfPig;
using UglyToad.PdfPig.Content;

namespace JobTracker.Application.Import;

public static class PdfTableReader
{
    public static List<List<string>> Read(Stream stream)
    {
        using var document = PdfDocument.Open(stream);
        var rows = new List<List<string>>();

        foreach (var page in document.GetPages())
        {
            var words = page.GetWords().ToList();
            if (words.Count == 0)
            {
                continue;
            }

            foreach (var line in GroupIntoLines(words))
            {
                var cells = BuildCells(line);
                if (cells.Count > 0)
                {
                    rows.Add(cells);
                }
            }
        }

        return rows;
    }

    private static List<List<Word>> GroupIntoLines(List<Word> words)
    {
        var lines = new List<List<Word>>();
        var ordered = words
            .OrderByDescending(word => word.BoundingBox.Bottom)
            .ThenBy(word => word.BoundingBox.Left)
            .ToList();

        foreach (var word in ordered)
        {
            if (lines.Count == 0)
            {
                lines.Add(new List<Word> { word });
                continue;
            }

            var currentLine = lines[^1];
            var referenceBottom = currentLine[0].BoundingBox.Bottom;
            if (Math.Abs(referenceBottom - word.BoundingBox.Bottom) <= 3)
            {
                currentLine.Add(word);
            }
            else
            {
                lines.Add(new List<Word> { word });
            }
        }

        return lines;
    }

    private static List<string> BuildCells(List<Word> line)
    {
        var ordered = line.OrderBy(word => word.BoundingBox.Left).ToList();
        var builder = new StringBuilder();
        double? previousRight = null;

        foreach (var word in ordered)
        {
            if (previousRight.HasValue)
            {
                var gap = word.BoundingBox.Left - previousRight.Value;
                var threshold = Math.Max(4.0, word.BoundingBox.Height * 0.5);
                builder.Append(gap >= threshold ? '\t' : ' ');
            }

            builder.Append(word.Text);
            previousRight = word.BoundingBox.Right;
        }

        return builder
            .ToString()
            .Split('\t')
            .Select(cell => cell.Trim())
            .Where(cell => cell.Length > 0)
            .ToList();
    }
}
