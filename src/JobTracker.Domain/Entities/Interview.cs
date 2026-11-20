namespace JobTracker.Domain.Entities;

public class Interview
{
    public int Id { get; private set; }

    public int JobApplicationId { get; private set; }

    public int Round { get; private set; }

    public DateTimeOffset Date { get; private set; }

    private Interview()
    {
    }

    public Interview(int jobApplicationId, int round, DateTimeOffset date)
    {
        if (jobApplicationId < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(jobApplicationId), "Job application id cannot be negative.");
        }

        if (round < 1 || round > 5)
        {
            throw new ArgumentOutOfRangeException(nameof(round), "Interview round must be between 1 and 5.");
        }

        if (date == default)
        {
            throw new ArgumentException("Interview date must be a valid timestamp.", nameof(date));
        }

        JobApplicationId = jobApplicationId;
        Round = round;
        Date = date.ToUniversalTime();
    }
}
