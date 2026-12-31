using JobTracker.Application.Services;
using JobTracker.Domain.Enums;
using System.Windows;
using System.Windows.Controls;

namespace JobTracker.Desktop;

public partial class AddApplicationWindow : Window
{
    private readonly JobApplicationService _service;

    public AddApplicationWindow(JobApplicationService service)
    {
        InitializeComponent();
        WindowFit.FitToWorkArea(this);
        _service = service;
        WorkModelBox.ItemsSource = Enum.GetValues(typeof(WorkModel));
        StatusBox.ItemsSource = new[] { ApplicationStatus.Applied, ApplicationStatus.Considering };
        StatusBox.SelectedItem = ApplicationStatus.Applied;
        AppliedAtPicker.SelectedDate = DateTime.Today;
        UpdateStatusDependentFields();
    }

    private void StatusBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        UpdateStatusDependentFields();
    }

    private void UpdateStatusDependentFields()
    {
        var considering = StatusBox.SelectedItem is ApplicationStatus status &&
                          status == ApplicationStatus.Considering;
        AppliedAtLabel.Text = considering ? "Saved Date" : "Applied Date";
        InterviewsPanel.Visibility = considering ? Visibility.Collapsed : Visibility.Visible;
    }

    private async void Save_Click(object sender, RoutedEventArgs e)
    {
        if (string.IsNullOrWhiteSpace(CompanyBox.Text) || string.IsNullOrWhiteSpace(RoleBox.Text))
        {
            MessageBox.Show("Company and Role are required.", "Validation Error");
            return;
        }

        int? contractMonths = null;
        if (!string.IsNullOrWhiteSpace(ContractMonthsBox.Text))
        {
            if (!int.TryParse(ContractMonthsBox.Text.Trim(), out var months) || months < 0)
            {
                MessageBox.Show("Contract Months must be a positive number.", "Validation Error");
                return;
            }
            contractMonths = months;
        }

        if (WorkModelBox.SelectedItem is not WorkModel selectedModel)
        {
            MessageBox.Show("Select a Work Model.", "Validation Error");
            return;
        }

        var selectedStatus = StatusBox.SelectedItem is ApplicationStatus status
            ? status
            : ApplicationStatus.Applied;
        var isConsidering = selectedStatus == ApplicationStatus.Considering;
        var appliedAt = new DateTimeOffset(AppliedAtPicker.SelectedDate ?? DateTime.Today, TimeSpan.Zero);
        var duplicate = await _service.FindDuplicateAsync(
            CompanyBox.Text, RoleBox.Text, appliedAt);
        if (duplicate != null)
        {
            var answer = MessageBox.Show(
                $"An application for {duplicate.CompanyName} - {duplicate.RoleTitle} already exists on the same date.\n\nIt may be the same job posting or a different opportunity. Add it anyway?",
                "Possible Duplicate", MessageBoxButton.YesNo, MessageBoxImage.Warning);
            if (answer != MessageBoxResult.Yes)
            {
                return;
            }
        }

        var interviewDates = isConsidering
            ? new List<DateTimeOffset?>()
            : new List<DateTimeOffset?>
            {
                ToUtcDate(Interview1Picker.SelectedDate),
                ToUtcDate(Interview2Picker.SelectedDate),
                ToUtcDate(Interview3Picker.SelectedDate),
                ToUtcDate(Interview4Picker.SelectedDate),
                ToUtcDate(Interview5Picker.SelectedDate)
            };

        try
        {
            await _service.AddApplicationAsync(
                CompanyBox.Text,
                RoleBox.Text,
                selectedModel,
                LocationBox.Text,
                SourceBox.Text,
                PostLinkBox.Text,
                CompanyWebsiteBox.Text,
                SalaryBox.Text,
                AskedSalaryBox.Text,
                contractMonths,
                TechStackBox.Text,
                NotesBox.Text,
                appliedAt: isConsidering ? null : appliedAt,
                interviewDates: interviewDates,
                followUpAt: ToUtcDate(FollowUpPicker.SelectedDate),
                status: selectedStatus,
                savedAt: isConsidering ? appliedAt : null
            );

            DialogResult = true;
            Close();
        }
        catch (Exception ex) when (ex is ArgumentException or InvalidOperationException)
        {
            MessageBox.Show(ex.Message, "Validation Error");
        }
    }

    private static DateTimeOffset? ToUtcDate(DateTime? date)
    {
        return date.HasValue ? new DateTimeOffset(date.Value, TimeSpan.Zero) : null;
    }

    private void Cancel_Click(object sender, RoutedEventArgs e)
    {
        DialogResult = false;
        Close();
    }
}
