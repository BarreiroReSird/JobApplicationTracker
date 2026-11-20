using JobTracker.Domain.Entities;
using JobTracker.Domain.Enums;

namespace JobTracker.UnitTests;

public class JobApplicationTests
{
    [Fact]
    public void Constructor_WithValidData_SetsProperties()
    {
        var app = new JobApplication("Company", "Developer", WorkModel.Remote);
        
        Assert.Equal("Company", app.CompanyName);
        Assert.Equal("Developer", app.RoleTitle);
        Assert.Equal(WorkModel.Remote, app.WorkModel);
        Assert.Equal(ApplicationStatus.Applied, app.CurrentStatus);
        Assert.Empty(app.StatusHistory);
    }

    [Fact]
    public void Constructor_WithEmptyCompany_ThrowsArgumentException()
    {
        Assert.Throws<ArgumentException>(() => 
            new JobApplication(" ", "Developer", WorkModel.Remote));
    }

    [Fact]
    public void Constructor_WithEmptyRole_ThrowsArgumentException()
    {
        Assert.Throws<ArgumentException>(() => 
            new JobApplication("Company", "", WorkModel.Remote));
    }

    [Fact]
    public void Constructor_WithInvalidWorkModel_ThrowsArgumentException()
    {
        Assert.Throws<ArgumentException>(() => 
            new JobApplication("Company", "Developer", (WorkModel)99));
    }

    [Fact]
    public void UpdateStatus_WithValidTransition_UpdatesStatusAndAddsHistory()
    {
        var app = new JobApplication("Company", "Developer", WorkModel.Remote);
        app.UpdateStatus(ApplicationStatus.Screening, "Passed resume screen");
        
        Assert.Equal(ApplicationStatus.Screening, app.CurrentStatus);
        Assert.Single(app.StatusHistory);
        
        var history = app.StatusHistory.First();
        Assert.Equal(ApplicationStatus.Applied, history.FromStatus);
        Assert.Equal(ApplicationStatus.Screening, history.ToStatus);
        Assert.Equal("Passed resume screen", history.Notes);
    }

    [Fact]
    public void UpdateStatus_WithSameStatus_ThrowsInvalidOperationException()
    {
        var app = new JobApplication("Company", "Developer", WorkModel.Remote);
        
        Assert.Throws<InvalidOperationException>(() => 
            app.UpdateStatus(ApplicationStatus.Applied));
    }

    [Fact]
    public void UpdateStatus_FromTerminalState_ThrowsInvalidOperationException()
    {
        var app = new JobApplication("Company", "Developer", WorkModel.Remote);
        app.UpdateStatus(ApplicationStatus.Rejected);
        
        Assert.Throws<InvalidOperationException>(() => 
            app.UpdateStatus(ApplicationStatus.Interview));
    }

    [Fact]
    public void UpdateStatus_FromGhostedToScreening_IsAllowed()
    {
        var app = new JobApplication("Company", "Developer", WorkModel.Remote);
        app.UpdateStatus(ApplicationStatus.Ghosted);
        
        app.UpdateStatus(ApplicationStatus.Screening);
        
        Assert.Equal(ApplicationStatus.Screening, app.CurrentStatus);
    }

    [Fact]
    public void GetAllowedNextStatuses_FromApplied_ReturnsActiveTransitions()
    {
        var app = new JobApplication("Company", "Developer", WorkModel.Remote);

        var allowed = app.GetAllowedNextStatuses();

        Assert.Contains(ApplicationStatus.Screening, allowed);
        Assert.Contains(ApplicationStatus.Interview, allowed);
        Assert.Contains(ApplicationStatus.Ghosted, allowed);
        Assert.DoesNotContain(ApplicationStatus.Applied, allowed);
    }

    [Fact]
    public void GetAllowedNextStatuses_FromTerminalStatus_ReturnsEmpty()
    {
        var app = new JobApplication("Company", "Developer", WorkModel.Remote);
        app.UpdateStatus(ApplicationStatus.Rejected);

        Assert.Empty(app.GetAllowedNextStatuses());
    }

    [Fact]
    public void UpdateDetails_UpdatesFields()
    {
        var app = new JobApplication("Company", "Developer", WorkModel.Remote);
        app.UpdateDetails("New York", "LinkedIn", ".NET", "$100k", "Some notes");
        
        Assert.Equal("New York", app.Location);
        Assert.Equal("LinkedIn", app.Source);
        Assert.Equal(".NET", app.TechStack);
        Assert.Equal("$100k", app.SalaryRange);
        Assert.Equal("Some notes", app.Notes);
    }

    [Fact]
    public void Constructor_WithJobDetails_SetsNewFields()
    {
        var app = new JobApplication("Company", "Developer", WorkModel.Hybrid,
            jobTitle: "Backend Developer", postLink: "https://example.com/job",
            companyWebsite: "https://example.com");

        Assert.Equal("Backend Developer", app.JobTitle);
        Assert.Equal("https://example.com/job", app.PostLink);
        Assert.Equal("https://example.com", app.CompanyWebsite);
    }

    [Fact]
    public void UpdateStatus_ToRejected_SetsRejectedAt()
    {
        var rejectedAt = new DateTimeOffset(2026, 11, 17, 0, 0, 0, TimeSpan.Zero);
        var app = new JobApplication("Company", "Developer", WorkModel.Remote);

        app.UpdateStatus(ApplicationStatus.Rejected, changedAt: rejectedAt);

        Assert.Equal(rejectedAt, app.RejectedAt);
        Assert.Null(app.HiredAt);
    }

    [Fact]
    public void UpdateStatus_ToOffer_SetsHiredAt()
    {
        var hiredAt = new DateTimeOffset(2026, 12, 1, 0, 0, 0, TimeSpan.Zero);
        var app = new JobApplication("Company", "Developer", WorkModel.Remote);

        app.UpdateStatus(ApplicationStatus.Offer, changedAt: hiredAt);

        Assert.Equal(hiredAt, app.HiredAt);
        Assert.Null(app.RejectedAt);
    }

    [Fact]
    public void AddInterview_ValidRounds_SetsDatesAndCount()
    {
        var app = new JobApplication("Company", "Developer", WorkModel.Remote);
        var first = new DateTimeOffset(2026, 11, 10, 0, 0, 0, TimeSpan.Zero);
        var second = new DateTimeOffset(2026, 11, 15, 0, 0, 0, TimeSpan.Zero);

        app.AddInterview(1, first);
        app.AddInterview(2, second);

        Assert.Equal(2, app.InterviewCount);
        Assert.Equal(first, app.InterviewDate1);
        Assert.Equal(second, app.InterviewDate2);
        Assert.Null(app.InterviewDate3);
    }

    [Fact]
    public void AddInterview_DuplicateRound_ThrowsInvalidOperationException()
    {
        var app = new JobApplication("Company", "Developer", WorkModel.Remote);
        app.AddInterview(1, new DateTimeOffset(2026, 11, 10, 0, 0, 0, TimeSpan.Zero));

        Assert.Throws<InvalidOperationException>(() =>
            app.AddInterview(1, new DateTimeOffset(2026, 11, 12, 0, 0, 0, TimeSpan.Zero)));
    }

    [Fact]
    public void AddInterview_InvalidRound_ThrowsArgumentOutOfRangeException()
    {
        var app = new JobApplication("Company", "Developer", WorkModel.Remote);

        Assert.Throws<ArgumentOutOfRangeException>(() =>
            app.AddInterview(6, new DateTimeOffset(2026, 11, 10, 0, 0, 0, TimeSpan.Zero)));
    }
}
