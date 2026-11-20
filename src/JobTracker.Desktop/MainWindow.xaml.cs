using JobTracker.Application.Services;
using JobTracker.Domain.Enums;
using System.Windows;

namespace JobTracker.Desktop;

public partial class MainWindow : Window
{
    private readonly JobApplicationService _service;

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
        InterviewText.Text = stats.InterviewCount.ToString();
        AvgResponseText.Text = stats.AverageResponseDays.ToString("0.0");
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
}
