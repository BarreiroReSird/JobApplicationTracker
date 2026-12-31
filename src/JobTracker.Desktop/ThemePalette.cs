using System.Windows.Media;

namespace JobTracker.Desktop;

public static class ThemePalette
{
    public const string Original = "Original";
    public const string Black = "Black";
    public const string Discord = "Discord";
    public const string Warm = "Warm";
    public const string Cool = "Cool";

    public static readonly string[] Names = { Original, Black, Discord, Warm, Cool };

    private static readonly Dictionary<string, string> DisplayNames = new()
    {
        [Original] = "Original (light)",
        [Black] = "Dark",
        [Discord] = "Discord",
        [Warm] = "Warm (Night Light - eye-friendly)",
        [Cool] = "Cool (Daylight - eye-friendly)"
    };

    public static string DisplayName(string name) =>
        DisplayNames.TryGetValue(name, out var display) ? display : name;

    public static string KeyForDisplayName(string display) =>
        Names.FirstOrDefault(n => DisplayName(n) == display) ?? display;

    private static readonly Dictionary<string, Dictionary<string, string>> Palettes = new()
    {
        [Original] = new()
        {
            ["WindowBackground"] = "#F3F4F6",
            ["Surface"] = "#FFFFFF",
            ["SurfaceAlt"] = "#F8F9FA",
            ["Border"] = "#E5E7EB",
            ["InputBorder"] = "#D1D5DB",
            ["NavActiveBackground"] = "#E5E7EB",
            ["TextPrimary"] = "#111827",
            ["TextSecondary"] = "#4B5563",
            ["TextMuted"] = "#6B7280",
            ["TextHint"] = "#9CA3AF",
            ["Accent"] = "#2563EB",
            ["AccentHover"] = "#1D4ED8",
            ["ButtonForeground"] = "#FFFFFF",
            ["CancelBackground"] = "#E5E7EB",
            ["CancelForeground"] = "#374151",
            ["CancelHover"] = "#D1D5DB",
            ["Chart1"] = "#3B82F6",
            ["Chart2"] = "#10B981",
            ["BarTrack"] = "#F3F4F6",
            ["RowSelectedForeground"] = "#111827",
            ["RowApplied"] = "#EFF6FF",
            ["RowConsidering"] = "#F5F3FF",
            ["RowInterview"] = "#FFFBEB",
            ["RowRejected"] = "#FEF2F2",
            ["RowGhosted"] = "#F3F4F6",
        },
        [Black] = new()
        {
            ["WindowBackground"] = "#0A0A0A",
            ["Surface"] = "#141414",
            ["SurfaceAlt"] = "#1C1C1C",
            ["Border"] = "#2E2E2E",
            ["InputBorder"] = "#3D3D3D",
            ["NavActiveBackground"] = "#2E2E2E",
            ["TextPrimary"] = "#F5F5F5",
            ["TextSecondary"] = "#D4D4D4",
            ["TextMuted"] = "#A3A3A3",
            ["TextHint"] = "#737373",
            ["Accent"] = "#FFFFFF",
            ["AccentHover"] = "#D4D4D4",
            ["ButtonForeground"] = "#0A0A0A",
            ["CancelBackground"] = "#2E2E2E",
            ["CancelForeground"] = "#D4D4D4",
            ["CancelHover"] = "#3D3D3D",
            ["Chart1"] = "#E5E5E5",
            ["Chart2"] = "#A3A3A3",
            ["BarTrack"] = "#1C1C1C",
            ["RowSelectedForeground"] = "#F5F5F5",
            ["RowApplied"] = "#0F1B2D",
            ["RowConsidering"] = "#1E1B2E",
            ["RowInterview"] = "#241E0B",
            ["RowRejected"] = "#2A1111",
            ["RowGhosted"] = "#1F1F1F",
        },
        [Discord] = new()
        {
            ["WindowBackground"] = "#313338",
            ["Surface"] = "#2B2D31",
            ["SurfaceAlt"] = "#1E1F22",
            ["Border"] = "#404249",
            ["InputBorder"] = "#4E5058",
            ["NavActiveBackground"] = "#404249",
            ["TextPrimary"] = "#DBDEE1",
            ["TextSecondary"] = "#B5BAC1",
            ["TextMuted"] = "#949BA4",
            ["TextHint"] = "#80848E",
            ["Accent"] = "#5865F2",
            ["AccentHover"] = "#4752C4",
            ["ButtonForeground"] = "#FFFFFF",
            ["CancelBackground"] = "#4E5058",
            ["CancelForeground"] = "#DBDEE1",
            ["CancelHover"] = "#6D6F78",
            ["Chart1"] = "#5865F2",
            ["Chart2"] = "#57F287",
            ["BarTrack"] = "#1E1F22",
            ["RowSelectedForeground"] = "#DBDEE1",
            ["RowApplied"] = "#1E2A3A",
            ["RowConsidering"] = "#241E33",
            ["RowInterview"] = "#2B2413",
            ["RowRejected"] = "#2C1719",
            ["RowGhosted"] = "#26272B",
        },
        [Warm] = new()
        {
            ["WindowBackground"] = "#E8D5A8",
            ["Surface"] = "#FAF1DC",
            ["SurfaceAlt"] = "#EEDCAF",
            ["Border"] = "#D8BF82",
            ["InputBorder"] = "#C6A862",
            ["NavActiveBackground"] = "#DEC98F",
            ["TextPrimary"] = "#3A2C0C",
            ["TextSecondary"] = "#584722",
            ["TextMuted"] = "#77653B",
            ["TextHint"] = "#95835B",
            ["Accent"] = "#B45309",
            ["AccentHover"] = "#92400E",
            ["ButtonForeground"] = "#FFFFFF",
            ["CancelBackground"] = "#E2CD9C",
            ["CancelForeground"] = "#4A3A12",
            ["CancelHover"] = "#D3BC7E",
            ["Chart1"] = "#D97706",
            ["Chart2"] = "#CA8A04",
            ["BarTrack"] = "#EADFB9",
            ["RowSelectedForeground"] = "#3A2C0C",
            ["RowApplied"] = "#F2E7C9",
            ["RowConsidering"] = "#F3EBD2",
            ["RowInterview"] = "#F7E6BB",
            ["RowRejected"] = "#F3D9C8",
            ["RowGhosted"] = "#EADFB9",
        },
        [Cool] = new()
        {
            ["WindowBackground"] = "#C4DAEE",
            ["Surface"] = "#EAF3FC",
            ["SurfaceAlt"] = "#D6E7F6",
            ["Border"] = "#A9C4E0",
            ["InputBorder"] = "#93B1D4",
            ["NavActiveBackground"] = "#B9D2E8",
            ["TextPrimary"] = "#0B2540",
            ["TextSecondary"] = "#27496B",
            ["TextMuted"] = "#436284",
            ["TextHint"] = "#6E87A3",
            ["Accent"] = "#0369A1",
            ["AccentHover"] = "#075985",
            ["ButtonForeground"] = "#FFFFFF",
            ["CancelBackground"] = "#C2DCEC",
            ["CancelForeground"] = "#1E3A5F",
            ["CancelHover"] = "#ADCCEA",
            ["Chart1"] = "#0284C7",
            ["Chart2"] = "#0891B2",
            ["BarTrack"] = "#D3E5F4",
            ["RowSelectedForeground"] = "#0B2540",
            ["RowApplied"] = "#DCEBF8",
            ["RowConsidering"] = "#E2EBF7",
            ["RowInterview"] = "#E4EEFA",
            ["RowRejected"] = "#E0E9F5",
            ["RowGhosted"] = "#D8E7F4",
        }
    };

    public static void Apply(string paletteName)
    {
        if (!Palettes.TryGetValue(paletteName, out var colors))
        {
            colors = Palettes[Original];
        }

        foreach (var (key, hex) in colors)
        {
            var color = (Color)ColorConverter.ConvertFromString(hex);
            System.Windows.Application.Current.Resources[key] = new SolidColorBrush(color);
        }
    }
}
