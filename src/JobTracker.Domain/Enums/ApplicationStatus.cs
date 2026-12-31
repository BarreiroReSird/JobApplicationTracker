namespace JobTracker.Domain.Enums;

// Numeric values are kept stable so existing database rows still map correctly.
public enum ApplicationStatus
{
    Applied = 0,
    Considering = 1,
    Interview = 3,
    Rejected = 5,
    Ghosted = 6
}
