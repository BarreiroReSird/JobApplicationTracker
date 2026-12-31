using JobTracker.Application.Services;
using JobTracker.Domain.Entities;
using JobTracker.Domain.Enums;
using System.Windows;
using System.Windows.Controls;

namespace JobTracker.Desktop;

public partial class EditApplicationWindow : Window
{
    private readonly JobApplicationService _service;
    private readonly JobApplication _app;

    public EditApplicationWindow(JobApplicationService service, JobApplication app)
    {
        InitializeComponent();
        WindowFit.FitToWorkArea(this);
        _service = service;
        _app = app;

        WorkModelBox.ItemsSource = Enum.GetValues(typeof(WorkModel));
        WorkModelBox.SelectedItem = app.WorkModel;

        var statusOptions = new List<ApplicationStatus> { app.CurrentStatus };
        statusOptions.AddRange(app.GetAllowedNextStatuses());
        StatusBox.ItemsSource = statusOptions;
        StatusBox.SelectedItem = app.CurrentStatus;
        StatusBox.SelectionChanged += StatusBox_SelectionChanged;

        CompanyBox.Text = app.CompanyName;
        RoleBox.Text = app.RoleTitle;
        LocationBox.Text = app.Location;
        SourceBox.Text = app.Source;
        PostLinkBox.Text = app.PostLink;
        CompanyWebsiteBox.Text = app.CompanyWebsite;
        TechStackBox.Text = app.TechStack;
        SalaryBox.Text = app.SalaryRange;
        AskedSalaryBox.Text = app.AskedSalaryRange;
        ContractMonthsBox.Text = app.ContractMonths?.ToString() ?? string.Empty;
        NotesBox.Text = app.Notes;

        AppliedAtPicker.SelectedDate = (app.CurrentStatus == ApplicationStatus.Considering
            ? app.SavedAt
            : app.AppliedAt).UtcDateTime;
        FollowUpPicker.SelectedDate = app.FollowUpAt?.UtcDateTime;
        RejectedAtPicker.SelectedDate = app.RejectedAt?.UtcDateTime;
        HiredAtPicker.SelectedDate = app.HiredAt?.UtcDateTime;
        Interview1Picker.SelectedDate = app.InterviewDate1?.UtcDateTime;
        Interview2Picker.SelectedDate = app.InterviewDate2?.UtcDateTime;
        Interview3Picker.SelectedDate = app.InterviewDate3?.UtcDateTime;
        Interview4Picker.SelectedDate = app.InterviewDate4?.UtcDateTime;
        Interview5Picker.SelectedDate = app.InterviewDate5?.UtcDateTime;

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
        AppliedAtLabel.Text = considering ? "Saved Date *" : "Applied Date *";
        InterviewsPanel.Visibility = considering ? Visibility.Collapsed : Visibility.Visible;
        OutcomeDatesPanel.Visibility = considering ? Visibility.Collapsed : Visibility.Visible;

        if (!considering &&
            _app.CurrentStatus == ApplicationStatus.Considering &&
            AppliedAtPicker.SelectedDate == _app.SavedAt.UtcDateTime.Date)
        {
            AppliedAtPicker.SelectedDate = DateTime.Today;
        }
    }

    private async void Save_Click(object sender, RoutedEventArgs e)
    {
        if (string.IsNullOrWhiteSpace(CompanyBox.Text) || string.IsNullOrWhiteSpace(RoleBox.Text))
        {
            MessageBox.Show("Company and Role are required.", "Validation Error");
            return;
        }

        if (WorkModelBox.SelectedItem is not WorkModel selectedModel)
        {
            MessageBox.Show("Select a Work Model.", "Validation Error");
            return;
        }

        var selectedStatus = StatusBox.SelectedItem is ApplicationStatus status
            ? status
            : _app.CurrentStatus;
        var isConsidering = selectedStatus == ApplicationStatus.Considering;

        if (AppliedAtPicker.SelectedDate is not DateTime appliedDate)
        {
            MessageBox.Show($"The {(isConsidering ? "Saved" : "Applied")} Date is required.", "Validation Error");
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

        var appliedAt = new DateTimeOffset(appliedDate, TimeSpan.Zero);
        var duplicate = await _service.FindDuplicateAsync(
            CompanyBox.Text, RoleBox.Text, appliedAt, excludeId: _app.Id);
        if (duplicate != null)
        {
            var answer = MessageBox.Show(
                $"Another application for {duplicate.CompanyName} - {duplicate.RoleTitle} already exists on the same date.\n\nIt may be the same job posting or a different opportunity. Save anyway?",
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
            var preApplied = _app.CurrentStatus == ApplicationStatus.Considering &&
                             selectedStatus == ApplicationStatus.Applied;
            if (preApplied)
            {
                _app.UpdateStatus(
                    ApplicationStatus.Applied,
                    "Status updated in the edit window",
                    appliedAt: appliedAt);
            }

            _app.Update(
                CompanyBox.Text,
                RoleBox.Text,
                selectedModel,
                LocationBox.Text,
                SourceBox.Text,
                PostLinkBox.Text,
                CompanyWebsiteBox.Text,
                TechStackBox.Text,
                SalaryBox.Text,
                AskedSalaryBox.Text,
                NotesBox.Text,
                appliedAt,
                interviewDates,
                contractMonths,
                isConsidering ? null : ToUtcDate(RejectedAtPicker.SelectedDate),
                isConsidering ? null : ToUtcDate(HiredAtPicker.SelectedDate),
                ToUtcDate(FollowUpPicker.SelectedDate),
                savedAt: isConsidering ? appliedAt : null);

            if (!preApplied &&
                StatusBox.SelectedItem is ApplicationStatus newStatus &&
                newStatus != _app.CurrentStatus)
            {
                _app.UpdateStatus(
                    newStatus,
                    "Status updated in the edit window",
                    appliedAt: newStatus == ApplicationStatus.Applied ? appliedAt : null);
            }

            await _service.UpdateApplicationAsync(_app);
            DialogResult = true;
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
    }
}
