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
        
        WorkModelBox.ItemsSource = Enum.GetValues(typeof(WorkModel));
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
        RejectedText.Text = stats.RejectedCount.ToString();
        OfferText.Text = stats.OfferCount.ToString();
        AvgResponseText.Text = stats.AverageResponseDays.ToString();
    }

    private async void AddButton_Click(object sender, RoutedEventArgs e)
    {
        if (string.IsNullOrWhiteSpace(CompanyBox.Text) || string.IsNullOrWhiteSpace(RoleBox.Text))
        {
            MessageBox.Show("Company and Role are required.");
            return;
        }

        if (WorkModelBox.SelectedItem is not WorkModel selectedModel)
        {
            MessageBox.Show("Please select a Work Model.");
            return;
        }

        await _service.AddApplicationAsync(
            CompanyBox.Text,
            RoleBox.Text,
            selectedModel,
            LocationBox.Text,
            SourceBox.Text
        );

        CompanyBox.Text = string.Empty;
        RoleBox.Text = string.Empty;
        LocationBox.Text = string.Empty;
        SourceBox.Text = string.Empty;

        await LoadDataAsync();
    }
}
