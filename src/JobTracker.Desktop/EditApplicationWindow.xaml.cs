using JobTracker.Application.Services;
using JobTracker.Domain.Entities;
using JobTracker.Domain.Enums;
using System.Windows;

namespace JobTracker.Desktop;

public partial class EditApplicationWindow : Window
{
    private readonly JobApplicationService _service;
    private readonly JobApplication _app;

    public EditApplicationWindow(JobApplicationService service, JobApplication app)
    {
        InitializeComponent();
        _service = service;
        _app = app;

        WorkModelBox.ItemsSource = Enum.GetValues(typeof(WorkModel));
        WorkModelBox.SelectedItem = app.WorkModel;

        var statusOptions = new List<ApplicationStatus> { app.CurrentStatus };
        statusOptions.AddRange(app.GetAllowedNextStatuses());
        StatusBox.ItemsSource = statusOptions;
        StatusBox.SelectedItem = app.CurrentStatus;

        CompanyBox.Text = app.CompanyName;
        JobTitleBox.Text = app.JobTitle;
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

        AppliedAtPicker.SelectedDate = app.AppliedAt.UtcDateTime;
        RejectedAtPicker.SelectedDate = app.RejectedAt?.UtcDateTime;
        HiredAtPicker.SelectedDate = app.HiredAt?.UtcDateTime;
        Interview1Picker.SelectedDate = app.InterviewDate1?.UtcDateTime;
        Interview2Picker.SelectedDate = app.InterviewDate2?.UtcDateTime;
        Interview3Picker.SelectedDate = app.InterviewDate3?.UtcDateTime;
        Interview4Picker.SelectedDate = app.InterviewDate4?.UtcDateTime;
        Interview5Picker.SelectedDate = app.InterviewDate5?.UtcDateTime;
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
            MessageBox.Show("Please select a Work Model.", "Validation Error");
            return;
        }

        if (AppliedAtPicker.SelectedDate is not DateTime appliedDate)
        {
            MessageBox.Show("Applied At is required.", "Validation Error");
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

        var interviewDates = new List<DateTimeOffset?>
        {
            ToUtcDate(Interview1Picker.SelectedDate),
            ToUtcDate(Interview2Picker.SelectedDate),
            ToUtcDate(Interview3Picker.SelectedDate),
            ToUtcDate(Interview4Picker.SelectedDate),
            ToUtcDate(Interview5Picker.SelectedDate)
        };

        try
        {
            _app.Update(
                CompanyBox.Text,
                JobTitleBox.Text,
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
                new DateTimeOffset(appliedDate, TimeSpan.Zero),
                interviewDates,
                contractMonths,
                ToUtcDate(RejectedAtPicker.SelectedDate),
                ToUtcDate(HiredAtPicker.SelectedDate));

            if (StatusBox.SelectedItem is ApplicationStatus newStatus && newStatus != _app.CurrentStatus)
            {
                _app.UpdateStatus(newStatus, "Status updated via edit window");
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
