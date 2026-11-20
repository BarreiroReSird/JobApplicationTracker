using JobTracker.Application.Services;
using JobTracker.Domain.Entities;
using JobTracker.Domain.Enums;
using System.Windows;
using System.Windows.Controls;

namespace JobTracker.Desktop;

public partial class MainWindow : Window
{
    private readonly JobApplicationService _service;
    private List<JobApplication> _allApps = new();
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
                a.RoleTitle.Contains(term, StringComparison.OrdinalIgnoreCase));
        }

        ApplicationsGrid.ItemsSource = result.ToList();
    }

    private void UpdateStatusControls()
    {
        if (ApplicationsGrid.SelectedItem is not JobApplication app)
        {
            SelectedAppText.Text = "Select an application to update status";
            NextStatusBox.ItemsSource = null;
            NextStatusBox.IsEnabled = false;
            UpdateStatusButton.IsEnabled = false;
            return;
        }

        var allowed = app.GetAllowedNextStatuses();
        SelectedAppText.Text = $"{app.CompanyName} - {app.RoleTitle} ({app.CurrentStatus})";
        NextStatusBox.ItemsSource = allowed;
        NextStatusBox.IsEnabled = allowed.Count > 0;
        UpdateStatusButton.IsEnabled = allowed.Count > 0;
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

    private async void UpdateStatusButton_Click(object sender, RoutedEventArgs e)
    {
        if (ApplicationsGrid.SelectedItem is not JobApplication app)
        {
            MessageBox.Show("Select an application first.", "No Selection");
            return;
        }

        if (NextStatusBox.SelectedItem is not ApplicationStatus newStatus)
        {
            MessageBox.Show("Select a new status first.", "No Status");
            return;
        }

        try
        {
            await _service.UpdateStatusAsync(app.Id, newStatus, string.Empty);
            await LoadDataAsync();
        }
        catch (InvalidOperationException ex)
        {
            MessageBox.Show(ex.Message, "Invalid Transition");
        }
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
