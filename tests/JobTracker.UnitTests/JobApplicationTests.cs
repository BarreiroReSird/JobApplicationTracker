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
}
