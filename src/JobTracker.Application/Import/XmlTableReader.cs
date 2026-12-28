using System.Xml.Linq;

namespace JobTracker.Application.Import;

public static class XmlTableReader
{
    public static List<List<List<string>>> ReadAll(string text)
    {
        var document = XDocument.Parse(text);
        var tables = new List<List<List<string>>>();

        var candidates = document.Descendants()
            .Where(e => e.HasElements)
            .GroupBy(e => (e.Parent, e.Name))
            .Select(g => new
            {
                Parent = g.Key.Parent,
                Name = g.Key.Name,
                Elements = g.ToList()
            })
            .OrderByDescending(g => g.Elements.Count)
            .ThenByDescending(g => g.Elements.Max(e => e.Elements().Count()))
            .ToList();

        foreach (var group in candidates)
        {
            var headers = group.Elements
                .SelectMany(e => e.Elements().Select(c => c.Name.LocalName))
                .Distinct()
                .ToList();

            if (headers.Count == 0)
            {
                continue;
            }

            var rows = group.Elements
                .Select(element => headers
                    .Select(header => element
                        .Elements()
                        .FirstOrDefault(c => c.Name.LocalName == header)
                        ?.Value.Trim() ?? string.Empty)
                    .ToList())
                .ToList();

            var table = new List<List<string>> { headers };
            table.AddRange(rows);
            tables.Add(table);
        }

        return tables;
    }
}
