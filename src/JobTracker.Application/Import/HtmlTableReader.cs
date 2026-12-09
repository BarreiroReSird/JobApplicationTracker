using HtmlAgilityPack;

namespace JobTracker.Application.Import;

public static class HtmlTableReader
{
    public static List<List<List<string>>> ReadAll(string html)
    {
        var document = new HtmlDocument();
        document.LoadHtml(html);

        var tables = document.DocumentNode.SelectNodes("//table");
        var result = new List<List<List<string>>>();

        if (tables == null)
        {
            return result;
        }

        foreach (var table in tables)
        {
            var rows = new List<List<string>>();
            var rowNodes = table.SelectNodes(".//tr");

            if (rowNodes != null)
            {
                foreach (var rowNode in rowNodes)
                {
                    var cells = new List<string>();
                    var cellNodes = rowNode.SelectNodes("./th|./td");
                    if (cellNodes == null)
                    {
                        continue;
                    }

                    foreach (var cellNode in cellNodes)
                    {
                        var text = HtmlEntity.DeEntitize(cellNode.InnerText).Trim();
                        cells.Add(text);

                        var colspanAttribute = cellNode.GetAttributeValue("colspan", "1");
                        if (int.TryParse(colspanAttribute, out var colspan) && colspan > 1)
                        {
                            for (var i = 1; i < colspan && i < 100; i++)
                            {
                                cells.Add(string.Empty);
                            }
                        }
                    }

                    if (cells.Count > 0)
                    {
                        rows.Add(cells);
                    }
                }
            }

            if (rows.Count > 0)
            {
                result.Add(rows);
            }
        }

        return result;
    }
}
