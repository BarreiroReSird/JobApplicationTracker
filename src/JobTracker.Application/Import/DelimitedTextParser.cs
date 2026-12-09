using System.Text;

namespace JobTracker.Application.Import;

public static class DelimitedTextParser
{
    public static List<List<string>> Parse(string text, char? delimiter = null)
    {
        if (text.Length > 0 && text[0] == '\uFEFF')
        {
            text = text[1..];
        }

        text = text.Replace("\r\n", "\n").Replace('\r', '\n');

        var separator = delimiter ?? DetectDelimiter(text);
        var rows = new List<List<string>>();
        var row = new List<string>();
        var field = new StringBuilder();
        var inQuotes = false;

        for (var i = 0; i < text.Length; i++)
        {
            var c = text[i];

            if (inQuotes)
            {
                if (c == '"')
                {
                    if (i + 1 < text.Length && text[i + 1] == '"')
                    {
                        field.Append('"');
                        i++;
                    }
                    else
                    {
                        inQuotes = false;
                    }
                }
                else
                {
                    field.Append(c);
                }

                continue;
            }

            if (c == '"')
            {
                inQuotes = true;
            }
            else if (c == separator)
            {
                row.Add(field.ToString());
                field.Clear();
            }
            else if (c == '\n')
            {
                row.Add(field.ToString());
                field.Clear();
                rows.Add(row);
                row = new List<string>();
            }
            else
            {
                field.Append(c);
            }
        }

        row.Add(field.ToString());
        if (row.Count > 1 || row[0].Length > 0)
        {
            rows.Add(row);
        }

        return rows;
    }

    private static char DetectDelimiter(string text)
    {
        var commas = 0;
        var tabs = 0;
        var semicolons = 0;
        var inQuotes = false;

        foreach (var c in text)
        {
            if (c == '"')
            {
                inQuotes = !inQuotes;
                continue;
            }

            if (inQuotes)
            {
                continue;
            }

            if (c == '\n')
            {
                break;
            }

            switch (c)
            {
                case ',':
                    commas++;
                    break;
                case '\t':
                    tabs++;
                    break;
                case ';':
                    semicolons++;
                    break;
            }
        }

        if (tabs >= commas && tabs >= semicolons && tabs > 0)
        {
            return '\t';
        }

        if (semicolons > commas && semicolons >= tabs)
        {
            return ';';
        }

        return ',';
    }
}
