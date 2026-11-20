using JobTracker.Application.Services;
using JobTracker.Domain.Entities;
using JobTracker.Domain.Enums;
using Microsoft.Win32;
using System.IO;
using System.Windows;
using System.Windows.Controls;

namespace JobTracker.Desktop;

public partial class MainWindow : Window
{
    private readonly JobApplicationService _service;
    private List<JobApplication> _allApps = new();
    private List<JobApplication> _filteredApps = new();
    private List<GhostItem> _ghosts = new();

    public MainWindow(JobApplicationService service)
    {
        InitializeComponent();
        _service = service;
        Loaded += MainWindow_Loaded;
    }

    private async void MainWindow_Loaded(object sender, RoutedEventArgs e)
    {
        StatusFilterBox.Items.Add("All Statuses");
        foreach (var status in Enum.GetValues<ApplicationStatus>())
        {
            StatusFilterBox.Items.Add(status);
        }
        StatusFilterBox.SelectedIndex = 0;

        await LoadDataAsync();
    }

    private async Task LoadDataAsync()
    {
        _allApps = await _service.GetApplicationsAsync();
        ApplyFilter();

        var stats = await _service.GetStatisticsAsync();
        TotalText.Text = stats.TotalApplications.ToString();
        ResponseRateText.Text = $"{stats.ResponseRate}%";
        InterviewRateText.Text = $"{stats.InterviewRate}%";
        AvgResponseText.Text = stats.AverageResponseDays.ToString("0.0");

        var ghosts = await _service.GetPossibleGhostsAsync();
        _ghosts = ghosts.Select(g => new GhostItem(g)).ToList();
        GhostsList.ItemsSource = _ghosts;

        if (_ghosts.Count == 0)
        {
            GhostPanel.Visibility = Visibility.Collapsed;
        }
        else
        {
            GhostPanel.Visibility = Visibility.Visible;
            GhostCountText.Text = $"{_ghosts.Count} possible ghost{(_ghosts.Count == 1 ? "" : "s")}";
        }
    }

    private void ApplyFilter()
    {
        IEnumerable<JobApplication> result = _allApps;

        if (StatusFilterBox.SelectedItem is ApplicationStatus status)
        {
            result = result.Where(a => a.CurrentStatus == status);
        }

        var term = SearchBox.Text?.Trim();
        if (!string.IsNullOrEmpty(term))
        {
            result = result.Where(a =>
                a.CompanyName.Contains(term, StringComparison.OrdinalIgnoreCase) ||
                a.JobTitle.Contains(term, StringComparison.OrdinalIgnoreCase) ||
                a.RoleTitle.Contains(term, StringComparison.OrdinalIgnoreCase) ||
                a.Location.Contains(term, StringComparison.OrdinalIgnoreCase) ||
                a.Source.Contains(term, StringComparison.OrdinalIgnoreCase) ||
                a.PostLink.Contains(term, StringComparison.OrdinalIgnoreCase) ||
                a.CompanyWebsite.Contains(term, StringComparison.OrdinalIgnoreCase) ||
                a.TechStack.Contains(term, StringComparison.OrdinalIgnoreCase) ||
                a.SalaryRange.Contains(term, StringComparison.OrdinalIgnoreCase) ||
                a.AskedSalaryRange.Contains(term, StringComparison.OrdinalIgnoreCase) ||
                a.Notes.Contains(term, StringComparison.OrdinalIgnoreCase) ||
                a.CurrentStatus.ToString().Contains(term, StringComparison.OrdinalIgnoreCase));
        }

        _filteredApps = result.ToList();
        ApplicationsGrid.ItemsSource = _filteredApps;
    }

    private void UpdateStatusControls()
    {
        if (ApplicationsGrid.SelectedItem is not JobApplication app)
        {
            SelectedAppText.Text = "Select an application";
            return;
        }

        SelectedAppText.Text = $"{app.CompanyName} - {app.RoleTitle} ({app.CurrentStatus})";
    }

    private void SearchBox_TextChanged(object sender, TextChangedEventArgs e)
    {
        ApplyFilter();
    }

    private void StatusFilterBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        ApplyFilter();
    }

    private void ApplicationsGrid_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        UpdateStatusControls();
    }

    private async void ApplicationsGrid_MouseDoubleClick(object sender, System.Windows.Input.MouseButtonEventArgs e)
    {
        if (ApplicationsGrid.SelectedItem is not JobApplication app)
        {
            return;
        }

        var editWindow = new EditApplicationWindow(_service, app);
        editWindow.Owner = this;
        if (editWindow.ShowDialog() == true)
        {
            await LoadDataAsync();
        }
    }

    private async void AddButton_Click(object sender, RoutedEventArgs e)
    {
        var addWindow = new AddApplicationWindow(_service);
        addWindow.Owner = this;
        if (addWindow.ShowDialog() == true)
        {
            await LoadDataAsync();
        }
    }

    private async void MarkGhosted_Click(object sender, RoutedEventArgs e)
    {
        if (GhostsList.SelectedItem is not GhostItem selected)
        {
            MessageBox.Show("Select an application in the ghosting list first.", "No Selection");
            return;
        }

        await _service.MarkAsGhostedAsync(selected.App.Id, "Marked as ghosted from the dashboard");
        await LoadDataAsync();
    }

    private async void ImportCsv_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new OpenFileDialog
        {
            Filter = "CSV files (*.csv)|*.csv",
            Title = "Import applications from CSV"
        };

        if (dialog.ShowDialog() != true)
        {
            return;
        }

        var content = await File.ReadAllTextAsync(dialog.FileName);
        var items = CareerCsvImporter.Parse(content);
        if (items.Count == 0)
        {
            MessageBox.Show("No valid applications found in this file.", "Import Failed");
            return;
        }

        var imported = await _service.ImportApplicationsAsync(items);
        MessageBox.Show(
            $"Imported {imported} application(s). {items.Count - imported} row(s) were skipped as duplicates or invalid.",
            "Import Complete");
        await LoadDataAsync();
    }

    private void ExportCsv_Click(object sender, RoutedEventArgs e)
    {
        ExportList(ExportService.ApplicationsToCsv, "csv", "JobTracker-Applications");
    }

    private void ExportMarkdown_Click(object sender, RoutedEventArgs e)
    {
        ExportList(ExportService.ApplicationsToMarkdown, "md", "JobTracker-Applications");
    }

    private async void ExportSummary_Click(object sender, RoutedEventArgs e)
    {
        var stats = await _service.GetStatisticsAsync();
        SaveExport(ExportService.StatisticsToMarkdown(stats), "md", "JobTracker-Summary");
    }

    private void ExportList(Func<IEnumerable<JobApplication>, string> exporter, string extension, string defaultName)
    {
        if (_filteredApps.Count == 0)
        {
            MessageBox.Show("There are no applications to export.", "Nothing to Export");
            return;
        }

        SaveExport(exporter(_filteredApps), extension, defaultName);
    }

    private void SaveExport(string content, string extension, string defaultName)
    {
        var dialog = new SaveFileDialog
        {
            Filter = $"{extension.ToUpper()} file (*.{extension})|*.{extension}",
            FileName = $"{defaultName}-{DateTime.Now:yyyyMMdd}.{extension}"
        };

        if (dialog.ShowDialog() == true)
        {
            File.WriteAllText(dialog.FileName, content);
            MessageBox.Show($"Exported to {dialog.FileName}", "Export Complete");
        }
    }

    private async void DeleteButton_Click(object sender, RoutedEventArgs e)
    {
        if (ApplicationsGrid.SelectedItem is not JobApplication app)
        {
            MessageBox.Show("Select an application first.", "No Selection");
            return;
        }

        var confirm = MessageBox.Show(
            $"Delete {app.CompanyName} - {app.RoleTitle}?",
            "Confirm Delete",
            MessageBoxButton.YesNo,
            MessageBoxImage.Warning);
        if (confirm != MessageBoxResult.Yes)
        {
            return;
        }

        await _service.DeleteApplicationAsync(app.Id);
        await LoadDataAsync();
    }

    private async void DeleteAllButton_Click(object sender, RoutedEventArgs e)
    {
        var confirm = MessageBox.Show(
            "Delete all applications? This cannot be undone.",
            "Confirm Delete All",
            MessageBoxButton.YesNo,
            MessageBoxImage.Warning);
        if (confirm != MessageBoxResult.Yes)
        {
            return;
        }

        await _service.DeleteAllApplicationsAsync();
        await LoadDataAsync();
    }

    private class GhostItem
    {
        public JobApplication App { get; }

        public GhostItem(JobApplication app)
        {
            App = app;
        }

        public string Display =>
            $"{App.CompanyName} - {App.RoleTitle} ({(int)(DateTimeOffset.UtcNow - App.LastUpdatedAt).TotalDays} days inactive)";
    }
}
