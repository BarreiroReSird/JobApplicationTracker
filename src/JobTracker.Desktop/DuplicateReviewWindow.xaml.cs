using System.Windows;
using System.Windows.Controls;
using JobTracker.Application.Models;

namespace JobTracker.Desktop;

public partial class DuplicateReviewWindow : Window
{
    private readonly List<DuplicateReviewRow> _rows = new();

    public List<ImportedApplication> ItemsToUpdate { get; private set; } = new();

    public DuplicateReviewWindow(List<ImportDuplicate> duplicates)
    {
        InitializeComponent();
        WindowFit.FitToWorkArea(this);
        SummaryText.Text =
            $"{duplicates.Count} candidatura(s) repetida(s) com diferenças encontradas. " +
            "Seleciona as que queres atualizar. As restantes mantêm a versão atual.";

        foreach (var duplicate in duplicates)
        {
            _rows.Add(new DuplicateReviewRow(duplicate));
        }

        DuplicatesGrid.ItemsSource = _rows;
        if (_rows.Count > 0)
        {
            DuplicatesGrid.SelectedIndex = 0;
        }
    }

    private void DuplicatesGrid_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        DifferencesGrid.ItemsSource =
            (DuplicatesGrid.SelectedItem as DuplicateReviewRow)?.Differences;
    }

    private void KeepAll_Click(object sender, RoutedEventArgs e)
    {
        foreach (var row in _rows)
        {
            row.Update = false;
        }

        DuplicatesGrid.Items.Refresh();
    }

    private void UpdateAll_Click(object sender, RoutedEventArgs e)
    {
        foreach (var row in _rows)
        {
            row.Update = true;
        }

        DuplicatesGrid.Items.Refresh();
    }

    private void Cancel_Click(object sender, RoutedEventArgs e)
    {
        DialogResult = false;
        Close();
    }

    private void Import_Click(object sender, RoutedEventArgs e)
    {
        ItemsToUpdate = _rows
            .Where(r => r.Update)
            .Select(r => r.Duplicate.Item)
            .ToList();
        DialogResult = true;
        Close();
    }

    private class DuplicateReviewRow
    {
        public ImportDuplicate Duplicate { get; }

        public string Title =>
            $"{Duplicate.Item.CompanyName} - {Duplicate.Item.RoleTitle} ({Duplicate.Item.AppliedAt:dd/MM/yyyy})";

        public string Origin => Duplicate.Existing != null ? "Já existe" : "Repetida no ficheiro";

        public int DifferenceCount => Duplicate.Differences.Count;

        public bool Update { get; set; }

        public List<ImportFieldDifference> Differences => Duplicate.Differences;

        public DuplicateReviewRow(ImportDuplicate duplicate)
        {
            Duplicate = duplicate;
        }
    }
}
