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
        app.UpdateStatus(ApplicationStatus.Interview, "Passed resume screen");
        
        Assert.Equal(ApplicationStatus.Interview, app.CurrentStatus);
        Assert.Single(app.StatusHistory);
        
        var history = app.StatusHistory.First();
        Assert.Equal(ApplicationStatus.Applied, history.FromStatus);
        Assert.Equal(ApplicationStatus.Interview, history.ToStatus);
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
    public void UpdateStatus_FromGhostedToInterview_IsAllowed()
    {
        var app = new JobApplication("Company", "Developer", WorkModel.Remote);
        app.UpdateStatus(ApplicationStatus.Ghosted);
        
        app.UpdateStatus(ApplicationStatus.Interview);
        
        Assert.Equal(ApplicationStatus.Interview, app.CurrentStatus);
    }

    [Fact]
    public void GetAllowedNextStatuses_FromApplied_ReturnsActiveTransitions()
    {
        var app = new JobApplication("Company", "Developer", WorkModel.Remote);

        var allowed = app.GetAllowedNextStatuses();

        Assert.Contains(ApplicationStatus.Interview, allowed);
        Assert.Contains(ApplicationStatus.Rejected, allowed);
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
            postLink: "https://example.com/job",
            companyWebsite: "https://example.com");

        Assert.Equal("https://example.com/job", app.PostLink);
        Assert.Equal("https://example.com", app.CompanyWebsite);
    }

    [Fact]
    public void UpdateStatus_ToRejected_SetsRejectedAt()
    {
        var rejectedAt = new DateTimeOffset(2026, 11, 17, 0, 0, 0, TimeSpan.Zero);
        var app = new JobApplication("Company", "Developer", WorkModel.Remote,
            appliedAt: new DateTimeOffset(2026, 11, 1, 0, 0, 0, TimeSpan.Zero));

        app.UpdateStatus(ApplicationStatus.Rejected, changedAt: rejectedAt);

        Assert.Equal(rejectedAt, app.RejectedAt);
        Assert.Null(app.HiredAt);
    }

    [Fact]
    public void AddInterview_ValidRounds_SetsDatesAndCount()
    {
        var app = new JobApplication("Company", "Developer", WorkModel.Remote,
            appliedAt: new DateTimeOffset(2026, 11, 1, 0, 0, 0, TimeSpan.Zero));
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
        var app = new JobApplication("Company", "Developer", WorkModel.Remote,
            appliedAt: new DateTimeOffset(2026, 11, 1, 0, 0, 0, TimeSpan.Zero));
        app.AddInterview(1, new DateTimeOffset(2026, 11, 10, 0, 0, 0, TimeSpan.Zero));

        Assert.Throws<InvalidOperationException>(() =>
            app.AddInterview(1, new DateTimeOffset(2026, 11, 12, 0, 0, 0, TimeSpan.Zero)));
    }

    [Fact]
    public void Update_WithValidData_UpdatesAllFieldsAndInterviews()
    {
        var app = new JobApplication("Old Co", "Dev", WorkModel.Remote,
            appliedAt: new DateTimeOffset(2026, 11, 1, 0, 0, 0, TimeSpan.Zero));
        app.AddInterview(1, new DateTimeOffset(2026, 11, 10, 0, 0, 0, TimeSpan.Zero));

        var appliedAt = new DateTimeOffset(2026, 10, 1, 0, 0, 0, TimeSpan.Zero);
        var interview2 = new DateTimeOffset(2026, 11, 15, 0, 0, 0, TimeSpan.Zero);

        app.Update(
            "New Co", "Senior Dev", WorkModel.OnSite,
            "Porto", "LinkedIn", "https://example.com/job", "https://example.com",
            "C#, .NET", "2000€", "2500€", "Notes here", appliedAt,
            new DateTimeOffset?[] { null, interview2 });

        Assert.Equal("New Co", app.CompanyName);
        Assert.Equal("Senior Dev", app.RoleTitle);
        Assert.Equal(WorkModel.OnSite, app.WorkModel);
        Assert.Equal("Porto", app.Location);
        Assert.Equal("LinkedIn", app.Source);
        Assert.Equal("https://example.com/job", app.PostLink);
        Assert.Equal("https://example.com", app.CompanyWebsite);
        Assert.Equal("C#, .NET", app.TechStack);
        Assert.Equal("2000€", app.SalaryRange);
        Assert.Equal("2500€", app.AskedSalaryRange);
        Assert.Equal("Notes here", app.Notes);
        Assert.Equal(appliedAt, app.AppliedAt);

        Assert.Equal(1, app.InterviewCount);
        Assert.Null(app.InterviewDate1);
        Assert.Equal(interview2, app.InterviewDate2);
    }

    [Fact]
    public void HiredDisplay_RejectedWithoutHired_ShowsCancelled()
    {
        var app = new JobApplication("Company", "Dev", WorkModel.Remote,
            appliedAt: new DateTimeOffset(2026, 11, 1, 0, 0, 0, TimeSpan.Zero));

        Assert.Equal(string.Empty, app.HiredDisplay);

        app.UpdateStatus(ApplicationStatus.Rejected, changedAt: new DateTimeOffset(2026, 11, 17, 0, 0, 0, TimeSpan.Zero));

        Assert.Equal("Cancelled", app.HiredDisplay);
    }

    [Fact]
    public void HiredDisplay_WithHiredAt_ShowsDate()
    {
        var app = new JobApplication("Company", "Dev", WorkModel.Remote);
        app.Update(
            "Company", "Dev", WorkModel.Remote,
            null, null, null, null, null, null, null, null,
            new DateTimeOffset(2026, 11, 1, 0, 0, 0, TimeSpan.Zero), new DateTimeOffset?[] { },
            hiredAt: new DateTimeOffset(2026, 11, 20, 0, 0, 0, TimeSpan.Zero));

        Assert.Equal("2026-11-20", app.HiredDisplay);
    }

    [Fact]
    public void Update_WithEmptyCompany_ThrowsArgumentException()
    {
        var app = new JobApplication("Company", "Dev", WorkModel.Remote);

        Assert.Throws<ArgumentException>(() =>
            app.Update(" ", "Dev", WorkModel.Remote, null, null, null, null,
                null, null, null, null, DateTimeOffset.UtcNow, Array.Empty<DateTimeOffset?>()));
    }

    [Fact]
    public void AddInterview_InvalidRound_ThrowsArgumentOutOfRangeException()
    {
        var app = new JobApplication("Company", "Developer", WorkModel.Remote,
            appliedAt: new DateTimeOffset(2026, 11, 1, 0, 0, 0, TimeSpan.Zero));

        Assert.Throws<ArgumentOutOfRangeException>(() =>
            app.AddInterview(6, new DateTimeOffset(2026, 11, 10, 0, 0, 0, TimeSpan.Zero)));
    }

    [Fact]
    public void DaysElapsed_ActiveApplication_CountsDaysUntilToday()
    {
        var app = new JobApplication("Company", "Developer", WorkModel.Remote, appliedAt: DateTimeOffset.UtcNow);

        Assert.Equal(0, app.DaysElapsed);
    }

    [Fact]
    public void DaysElapsed_RejectedApplication_CountsDaysUntilRejection()
    {
        var now = new DateTimeOffset(2026, 11, 20, 12, 0, 0, TimeSpan.Zero);
        var app = new JobApplication("Company", "Developer", WorkModel.Remote, appliedAt: now.AddDays(-10));
        app.UpdateStatus(ApplicationStatus.Rejected, changedAt: now.AddDays(-4));

        Assert.Equal(6, app.DaysElapsed);
    }

    [Fact]
    public void Constructor_WithFutureAppliedAt_ThrowsArgumentException()
    {
        Assert.Throws<ArgumentException>(() =>
            new JobApplication("Company", "Developer", WorkModel.Remote,
                appliedAt: DateTimeOffset.UtcNow.AddDays(1)));
    }

    [Fact]
    public void AddInterview_WithDateBeforeAppliedAt_ThrowsArgumentException()
    {
        var app = new JobApplication("Company", "Developer", WorkModel.Remote,
            appliedAt: new DateTimeOffset(2026, 11, 10, 0, 0, 0, TimeSpan.Zero));

        Assert.Throws<ArgumentException>(() =>
            app.AddInterview(1, new DateTimeOffset(2026, 11, 5, 0, 0, 0, TimeSpan.Zero)));
    }

    [Fact]
    public void AddInterview_WithSameDayAsAppliedAt_IsAllowed()
    {
        var appliedAt = new DateTimeOffset(2026, 11, 10, 0, 0, 0, TimeSpan.Zero);
        var app = new JobApplication("Company", "Developer", WorkModel.Remote, appliedAt: appliedAt);

        app.AddInterview(1, appliedAt);

        Assert.Equal(1, app.InterviewCount);
    }

    [Fact]
    public void Update_WithFutureAppliedAt_ThrowsArgumentException()
    {
        var app = new JobApplication("Company", "Dev", WorkModel.Remote);

        Assert.Throws<ArgumentException>(() =>
            app.Update("Company", "Dev", WorkModel.Remote, null, null, null, null,
                null, null, null, null, DateTimeOffset.UtcNow.AddDays(1), Array.Empty<DateTimeOffset?>()));
    }

    [Fact]
    public void Update_WithRejectedAtBeforeAppliedAt_ThrowsArgumentException()
    {
        var app = new JobApplication("Company", "Dev", WorkModel.Remote,
            appliedAt: new DateTimeOffset(2026, 11, 10, 0, 0, 0, TimeSpan.Zero));

        Assert.Throws<ArgumentException>(() =>
            app.Update("Company", "Dev", WorkModel.Remote, null, null, null, null,
                null, null, null, null, app.AppliedAt, Array.Empty<DateTimeOffset?>(),
                rejectedAt: new DateTimeOffset(2026, 11, 5, 0, 0, 0, TimeSpan.Zero)));
    }

    [Fact]
    public void Update_WithHiredAtBeforeAppliedAt_ThrowsArgumentException()
    {
        var app = new JobApplication("Company", "Dev", WorkModel.Remote,
            appliedAt: new DateTimeOffset(2026, 11, 10, 0, 0, 0, TimeSpan.Zero));

        Assert.Throws<ArgumentException>(() =>
            app.Update("Company", "Dev", WorkModel.Remote, null, null, null, null,
                null, null, null, null, app.AppliedAt, Array.Empty<DateTimeOffset?>(),
                hiredAt: new DateTimeOffset(2026, 11, 5, 0, 0, 0, TimeSpan.Zero)));
    }

    [Fact]
    public void Update_WithInterviewBeforeAppliedAt_ThrowsArgumentException()
    {
        var app = new JobApplication("Company", "Dev", WorkModel.Remote,
            appliedAt: new DateTimeOffset(2026, 11, 10, 0, 0, 0, TimeSpan.Zero));

        Assert.Throws<ArgumentException>(() =>
            app.Update("Company", "Dev", WorkModel.Remote, null, null, null, null,
                null, null, null, null, app.AppliedAt,
                new DateTimeOffset?[] { new DateTimeOffset(2026, 11, 5, 0, 0, 0, TimeSpan.Zero) }));
    }

    [Fact]
    public void Constructor_NormalizesLinks_AddsHttpsAndLowercaseHost()
    {
        var app = new JobApplication("Company", "Dev", WorkModel.Remote,
            postLink: "LinkedIn.com/Jobs/123", companyWebsite: "HTTP://Example.com");

        Assert.Equal("https://linkedin.com/Jobs/123", app.PostLink);
        Assert.Equal("http://example.com", app.CompanyWebsite);
    }

    [Fact]
    public void Constructor_WithInvalidPostLink_ThrowsArgumentException()
    {
        Assert.Throws<ArgumentException>(() =>
            new JobApplication("Company", "Dev", WorkModel.Remote, postLink: "not a url"));

        Assert.Throws<ArgumentException>(() =>
            new JobApplication("Company", "Dev", WorkModel.Remote, postLink: "ftp://example.com/file"));
    }

    [Fact]
    public void UpdateDetails_WithInvalidCompanyWebsite_ThrowsArgumentException()
    {
        var app = new JobApplication("Company", "Dev", WorkModel.Remote);

        Assert.Throws<ArgumentException>(() =>
            app.UpdateDetails(null, null, null, null, companyWebsite: "not a url"));
    }

    [Fact]
    public void UpdateStatus_ToInterview_SetsReplyReceivedAt()
    {
        var replyAt = new DateTimeOffset(2026, 11, 10, 0, 0, 0, TimeSpan.Zero);
        var app = new JobApplication("Company", "Dev", WorkModel.Remote,
            appliedAt: new DateTimeOffset(2026, 11, 1, 0, 0, 0, TimeSpan.Zero));

        app.UpdateStatus(ApplicationStatus.Interview, changedAt: replyAt);

        Assert.Equal(replyAt, app.ReplyReceivedAt);
    }

    [Fact]
    public void UpdateStatus_ToRejected_DoesNotSetReplyReceivedAt()
    {
        var app = new JobApplication("Company", "Dev", WorkModel.Remote,
            appliedAt: new DateTimeOffset(2026, 11, 1, 0, 0, 0, TimeSpan.Zero));

        app.UpdateStatus(ApplicationStatus.Rejected);

        Assert.Null(app.ReplyReceivedAt);
    }

    [Fact]
    public void UpdateStatus_InterviewAgain_KeepsFirstReplyReceivedAt()
    {
        var firstReply = new DateTimeOffset(2026, 11, 10, 0, 0, 0, TimeSpan.Zero);
        var app = new JobApplication("Company", "Dev", WorkModel.Remote,
            appliedAt: new DateTimeOffset(2026, 11, 1, 0, 0, 0, TimeSpan.Zero));

        app.UpdateStatus(ApplicationStatus.Interview, changedAt: firstReply);
        app.UpdateStatus(ApplicationStatus.Ghosted, changedAt: firstReply.AddDays(10));
        app.UpdateStatus(ApplicationStatus.Interview, changedAt: firstReply.AddDays(20));

        Assert.Equal(firstReply, app.ReplyReceivedAt);
    }

    [Fact]
    public void UpdateStatus_WithFutureChangedAt_ThrowsArgumentException()
    {
        var app = new JobApplication("Company", "Dev", WorkModel.Remote);

        Assert.Throws<ArgumentException>(() =>
            app.UpdateStatus(ApplicationStatus.Interview, changedAt: DateTimeOffset.UtcNow.AddDays(1)));
    }

    [Fact]
    public void UpdateDetails_WithFutureUpdatedAt_ThrowsArgumentException()
    {
        var app = new JobApplication("Company", "Dev", WorkModel.Remote);

        Assert.Throws<ArgumentException>(() =>
            app.UpdateDetails(null, null, null, null, updatedAt: DateTimeOffset.UtcNow.AddDays(1)));
    }

    [Fact]
    public void Constructor_WithConsideringStatus_SetsSavedAndAppliedDates()
    {
        var savedAt = new DateTimeOffset(2026, 11, 1, 0, 0, 0, TimeSpan.Zero);

        var app = new JobApplication("Company", "Dev", WorkModel.Remote,
            savedAt: savedAt, status: ApplicationStatus.Considering);

        Assert.Equal(ApplicationStatus.Considering, app.CurrentStatus);
        Assert.Equal(savedAt, app.SavedAt);
        Assert.Equal(savedAt, app.AppliedAt);
        Assert.Empty(app.StatusHistory);
    }

    [Fact]
    public void Constructor_WithInvalidInitialStatus_ThrowsArgumentException()
    {
        Assert.Throws<ArgumentException>(() =>
            new JobApplication("Company", "Dev", WorkModel.Remote, status: ApplicationStatus.Interview));
    }

    [Fact]
    public void Constructor_WithFutureSavedAt_ThrowsArgumentException()
    {
        Assert.Throws<ArgumentException>(() =>
            new JobApplication("Company", "Dev", WorkModel.Remote,
                savedAt: DateTimeOffset.UtcNow.AddDays(1), status: ApplicationStatus.Considering));
    }

    [Fact]
    public void GetAllowedNextStatuses_FromConsidering_ReturnsOnlyApplied()
    {
        var app = new JobApplication("Company", "Dev", WorkModel.Remote,
            status: ApplicationStatus.Considering);

        var allowed = app.GetAllowedNextStatuses();

        Assert.Equal(new[] { ApplicationStatus.Applied }, allowed);
    }

    [Fact]
    public void UpdateStatus_ConsideringToApplied_SetsAppliedAtAndKeepsSavedAt()
    {
        var savedAt = new DateTimeOffset(2026, 11, 1, 0, 0, 0, TimeSpan.Zero);
        var appliedAt = new DateTimeOffset(2026, 11, 5, 0, 0, 0, TimeSpan.Zero);
        var app = new JobApplication("Company", "Dev", WorkModel.Remote,
            savedAt: savedAt, status: ApplicationStatus.Considering);

        app.UpdateStatus(ApplicationStatus.Applied, changedAt: appliedAt, appliedAt: appliedAt);

        Assert.Equal(ApplicationStatus.Applied, app.CurrentStatus);
        Assert.Equal(appliedAt, app.AppliedAt);
        Assert.Equal(savedAt, app.SavedAt);
        var history = Assert.Single(app.StatusHistory);
        Assert.Equal(ApplicationStatus.Considering, history.FromStatus);
        Assert.Equal(ApplicationStatus.Applied, history.ToStatus);
    }

    [Fact]
    public void UpdateStatus_AppliedToConsidering_IsNotAllowed()
    {
        var app = new JobApplication("Company", "Dev", WorkModel.Remote);

        Assert.Throws<InvalidOperationException>(() =>
            app.UpdateStatus(ApplicationStatus.Considering));
    }

    [Fact]
    public void AddInterview_OnConsideringApplication_ThrowsInvalidOperationException()
    {
        var app = new JobApplication("Company", "Dev", WorkModel.Remote,
            status: ApplicationStatus.Considering);

        Assert.Throws<InvalidOperationException>(() =>
            app.AddInterview(1, DateTimeOffset.UtcNow));
    }

    [Fact]
    public void Update_OnConsideringApplicationWithInterviewDates_ThrowsArgumentException()
    {
        var app = new JobApplication("Company", "Dev", WorkModel.Remote,
            status: ApplicationStatus.Considering);
        var appliedAt = new DateTimeOffset(2026, 11, 1, 0, 0, 0, TimeSpan.Zero);

        Assert.Throws<ArgumentException>(() =>
            app.Update(
                "Company", "Dev", WorkModel.Remote,
                null, null, null, null, null, null, null, null,
                appliedAt,
                new List<DateTimeOffset?> { appliedAt.AddDays(5) }));
    }

    [Fact]
    public void Update_OnConsideringApplicationWithoutInterviewDates_Succeeds()
    {
        var app = new JobApplication("Company", "Dev", WorkModel.Remote,
            status: ApplicationStatus.Considering);
        var appliedAt = new DateTimeOffset(2026, 11, 1, 0, 0, 0, TimeSpan.Zero);

        app.Update(
            "Company", "Dev", WorkModel.Remote,
            null, null, null, null, null, null, null, null,
            appliedAt,
            new List<DateTimeOffset?> { null, null, null, null, null });

        Assert.Equal(ApplicationStatus.Considering, app.CurrentStatus);
        Assert.Empty(app.Interviews);
    }
}
