using JobTracker.Domain.Entities;
using JobTracker.Domain.Enums;

namespace JobTracker.UnitTests;

public class StatusHistoryTests
{
    [Fact]
    public void Constructor_WithZeroId_DoesNotThrow()
    {
        var history = new StatusHistory(0, ApplicationStatus.Applied, ApplicationStatus.Screening);
        Assert.Equal(0, history.JobApplicationId);
    }

    [Fact]
    public void Constructor_WithNegativeId_ThrowsArgumentOutOfRangeException()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => 
            new StatusHistory(-1, ApplicationStatus.Applied, ApplicationStatus.Screening));
    }

    [Fact]
    public void Constructor_WithInvalidFromStatus_ThrowsArgumentException()
    {
        Assert.Throws<ArgumentException>(() => 
            new StatusHistory(1, (ApplicationStatus)99, ApplicationStatus.Screening));
    }

    [Fact]
    public void Constructor_WithInvalidToStatus_ThrowsArgumentException()
    {
        Assert.Throws<ArgumentException>(() => 
            new StatusHistory(1, ApplicationStatus.Applied, (ApplicationStatus)99));
    }

    [Fact]
    public void Constructor_WithSameStatus_ThrowsArgumentException()
    {
        Assert.Throws<ArgumentException>(() => 
            new StatusHistory(1, ApplicationStatus.Applied, ApplicationStatus.Applied));
    }

    [Fact]
    public void Constructor_WithoutChangedAt_SetsUtcNow()
    {
        var history = new StatusHistory(1, ApplicationStatus.Applied, ApplicationStatus.Screening);
        
        var timeDifference = DateTimeOffset.UtcNow - history.ChangedAt;
        Assert.True(timeDifference.TotalSeconds < 5);
    }

    [Fact]
    public void Constructor_WithDefaultChangedAt_ThrowsArgumentException()
    {
        Assert.Throws<ArgumentException>(() => 
            new StatusHistory(1, ApplicationStatus.Applied, ApplicationStatus.Screening, null, default(DateTimeOffset)));
    }

    [Fact]
    public void Constructor_WithNotes_TrimsNotes()
    {
        var history = new StatusHistory(1, ApplicationStatus.Applied, ApplicationStatus.Screening, "  test  ");
        Assert.Equal("test", history.Notes);
    }
}
