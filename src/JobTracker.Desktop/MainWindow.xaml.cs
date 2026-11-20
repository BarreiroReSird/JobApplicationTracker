using JobTracker.Application.Services;
using JobTracker.Domain.Entities;
using System.Windows;

namespace JobTracker.Desktop;

public partial class MainWindow : Window
{
    private readonly JobApplicationService _service;
    private List<GhostItem> _ghosts = new();

    public MainWindow(JobApplicationService service)
    {
        InitializeComponent();
        _service = service;
        Loaded += MainWindow_Loaded;
    }

    private async void MainWindow_Loaded(object sender, RoutedEventArgs e)
    {
        await LoadDataAsync();
    }

    private async Task LoadDataAsync()
    {
        var apps = await _service.GetApplicationsAsync();
        ApplicationsGrid.ItemsSource = apps;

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
