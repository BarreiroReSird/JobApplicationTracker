using System.Windows;

namespace JobTracker.Desktop;

internal static class WindowFit
{
    public static void FitToWorkArea(Window window)
    {
        var area = SystemParameters.WorkArea;
        if (window.Width is double width && width > area.Width)
        {
            window.Width = area.Width;
        }

        if (window.Height is double height && height > area.Height)
        {
            window.Height = area.Height;
        }

        window.MaxWidth = area.Width;
        window.MaxHeight = area.Height;
    }
}
