using System.Windows;
using JobTracker.Application.Models;

namespace JobTracker.Desktop;

public partial class ImportPreviewWindow : Window
{
    public ImportPreviewWindow(List<ImportedApplication> items, string fileName)
    {
        InitializeComponent();
        WindowFit.FitToWorkArea(this);
        SummaryText.Text = $"{items.Count} candidatura(s) encontrada(s) em {fileName}.";
        PreviewGrid.ItemsSource = items;
    }

    private void Cancel_Click(object sender, RoutedEventArgs e)
    {
        DialogResult = false;
        Close();
    }

    private void Import_Click(object sender, RoutedEventArgs e)
    {
        DialogResult = true;
        Close();
    }
}
