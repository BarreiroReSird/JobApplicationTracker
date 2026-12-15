using System.Text;

namespace JobTracker.Application.Import;

public static class SqlDumpReader
{
    public static List<List<List<string>>> ReadAll(string text)
    {
        var tables = new Dictionary<string, List<List<string>>>();
        var position = 0;

        while (position < text.Length)
        {
            var insertIndex = IndexOfKeyword(text, "INSERT", position);
            if (insertIndex < 0)
            {
                break;
            }

            position = ParseInsert(text, insertIndex, tables);
        }

        return tables.Values.ToList();
    }

    private static int ParseInsert(string text, int start, Dictionary<string, List<List<string>>> tables)
    {
        var position = start + "INSERT".Length;
        if (!TrySkipKeyword(text, ref position, "INTO"))
        {
            return start + 6;
        }

        SkipWhitespaceAndComments(text, ref position);
        var tableName = ParseIdentifier(text, ref position);
        if (tableName.Length == 0)
        {
            return position;
        }

        SkipWhitespaceAndComments(text, ref position);
        var columns = new List<string>();
        if (position < text.Length && text[position] == '(')
        {
            columns = ParseColumnList(text, ref position);
        }

        if (!TrySkipKeyword(text, ref position, "VALUES"))
        {
            return position;
        }

        var key = $"{tableName}|{string.Join(",", columns)}";
        if (!tables.TryGetValue(key, out var rows))
        {
            rows = new List<List<string>>();
            if (columns.Count > 0)
            {
                rows.Add(columns);
            }

            tables[key] = rows;
        }

        while (position < text.Length)
        {
            SkipWhitespaceAndComments(text, ref position);
            if (position >= text.Length || text[position] != '(')
            {
                break;
            }

            var values = ParseTuple(text, ref position);
            if (values != null)
            {
                rows.Add(values);
            }

            SkipWhitespaceAndComments(text, ref position);
            if (position < text.Length && text[position] == ',')
            {
                position++;
                continue;
            }

            break;
        }

        var semicolon = text.IndexOf(';', position);
        return semicolon >= 0 ? semicolon + 1 : text.Length;
    }

    private static List<string>? ParseTuple(string text, ref int position)
    {
        if (position >= text.Length || text[position] != '(')
        {
            return null;
        }

        position++;
        var values = new List<string>();
        while (position < text.Length)
        {
            SkipWhitespaceAndComments(text, ref position);
            if (position >= text.Length)
            {
                return null;
            }

            if (text[position] == ')')
            {
                position++;
                return values;
            }

            values.Add(ParseValue(text, ref position));

            SkipWhitespaceAndComments(text, ref position);
            if (position < text.Length && text[position] == ',')
            {
                position++;
                continue;
            }

            if (position < text.Length && text[position] == ')')
            {
                position++;
                return values;
            }

            return null;
        }

        return null;
    }

    private static string ParseValue(string text, ref int position)
    {
        if (position >= text.Length)
        {
            return string.Empty;
        }

        var c = text[position];
        if (c == 'N' || c == 'n')
        {
            if (MatchesKeyword(text, position, "NULL"))
            {
                position += 4;
                return string.Empty;
            }
        }

        if (c == '\'' || c == '"' || c == '`')
        {
            var quote = c;
            position++;
            var builder = new StringBuilder();
            while (position < text.Length)
            {
                var ch = text[position++];
                if (ch == quote)
                {
                    if (position < text.Length && text[position] == quote)
                    {
                        builder.Append(quote);
                        position++;
                        continue;
                    }

                    break;
                }

                builder.Append(ch);
            }

            return builder.ToString();
        }

        var start = position;
        while (position < text.Length && text[position] != ',' && text[position] != ')')
        {
            position++;
        }

        return text[start..position].Trim();
    }

    private static List<string> ParseColumnList(string text, ref int position)
    {
        var columns = new List<string>();
        if (position >= text.Length || text[position] != '(')
        {
            return columns;
        }

        position++;
        while (position < text.Length)
        {
            SkipWhitespaceAndComments(text, ref position);
            if (position >= text.Length)
            {
                break;
            }

            if (text[position] == ')')
            {
                position++;
                break;
            }

            var name = ParseIdentifier(text, ref position);
            if (name.Length > 0)
            {
                columns.Add(name);
            }

            SkipWhitespaceAndComments(text, ref position);
            if (position < text.Length && text[position] == ',')
            {
                position++;
            }
        }

        return columns;
    }

    private static string ParseIdentifier(string text, ref int position)
    {
        var name = ParseSingleIdentifier(text, ref position);
        while (name.Length > 0)
        {
            SkipWhitespaceAndComments(text, ref position);
            if (position >= text.Length || text[position] != '.')
            {
                break;
            }

            position++;
            name = ParseSingleIdentifier(text, ref position);
        }

        return name;
    }

    private static string ParseSingleIdentifier(string text, ref int position)
    {
        SkipWhitespaceAndComments(text, ref position);
        if (position >= text.Length)
        {
            return string.Empty;
        }

        var c = text[position];
        if (c == '[')
        {
            var end = text.IndexOf(']', position + 1);
            if (end < 0)
            {
                return string.Empty;
            }

            var name = text[(position + 1)..end];
            position = end + 1;
            return name;
        }

        if (c == '"' || c == '`')
        {
            var quote = c;
            var start = ++position;
            while (position < text.Length && text[position] != quote)
            {
                position++;
            }

            var name = text[start..position];
            position++;
            return name;
        }

        var nameStart = position;
        while (position < text.Length && (char.IsLetterOrDigit(text[position]) || text[position] is '_' or '$'))
        {
            position++;
        }

        return text[nameStart..position];
    }

    private static int IndexOfKeyword(string text, string keyword, int start)
    {
        var index = text.IndexOf(keyword, start, StringComparison.OrdinalIgnoreCase);
        while (index >= 0)
        {
            var beforeOk = index == 0 || !IsIdentifierChar(text[index - 1]);
            var after = index + keyword.Length;
            var afterOk = after >= text.Length || !IsIdentifierChar(text[after]);
            if (beforeOk && afterOk)
            {
                return index;
            }

            index = text.IndexOf(keyword, index + 1, StringComparison.OrdinalIgnoreCase);
        }

        return -1;
    }

    private static bool TrySkipKeyword(string text, ref int position, string keyword)
    {
        SkipWhitespaceAndComments(text, ref position);
        if (MatchesKeyword(text, position, keyword))
        {
            position += keyword.Length;
            return true;
        }

        return false;
    }

    private static bool MatchesKeyword(string text, int position, string keyword)
    {
        if (position + keyword.Length > text.Length)
        {
            return false;
        }

        if (!text.AsSpan(position, keyword.Length).Equals(keyword.AsSpan(), StringComparison.OrdinalIgnoreCase))
        {
            return false;
        }

        var after = position + keyword.Length;
        return after >= text.Length || !IsIdentifierChar(text[after]);
    }

    private static bool IsIdentifierChar(char c)
    {
        return char.IsLetterOrDigit(c) || c == '_';
    }

    private static void SkipWhitespaceAndComments(string text, ref int position)
    {
        while (position < text.Length)
        {
            if (char.IsWhiteSpace(text[position]))
            {
                position++;
                continue;
            }

            if (text[position] == '-' && position + 1 < text.Length && text[position + 1] == '-')
            {
                var end = text.IndexOf('\n', position);
                position = end < 0 ? text.Length : end + 1;
                continue;
            }

            if (text[position] == '/' && position + 1 < text.Length && text[position + 1] == '*')
            {
                var end = text.IndexOf("*/", position + 2, StringComparison.Ordinal);
                position = end < 0 ? text.Length : end + 2;
                continue;
            }

            break;
        }
    }
}
