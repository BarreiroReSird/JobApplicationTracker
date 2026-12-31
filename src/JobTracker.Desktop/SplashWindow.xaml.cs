using System.Windows;

namespace JobTracker.Desktop;

public partial class SplashWindow : Window
{
    public SplashWindow()
    {
        InitializeComponent();
        WindowFit.FitToWorkArea(this);
    }
}
