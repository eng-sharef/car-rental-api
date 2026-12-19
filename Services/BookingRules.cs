namespace CarRental.Api.Services;

public static class BookingRules
{
    public const int MaxRentalDays = 30;

    public static int Days(DateOnly start, DateOnly end) =>
        end.DayNumber - start.DayNumber;

    public static string? Validate(DateOnly start, DateOnly end, DateOnly today)
    {
        if (start < today)
        {
            return "Start date cannot be in the past.";
        }

        if (end <= start)
        {
            return "End date must be after start date.";
        }

        if (Days(start, end) > MaxRentalDays)
        {
            return $"Maximum rental period is {MaxRentalDays} days.";
        }

        return null;
    }

    public static decimal CalculateTotal(DateOnly start, DateOnly end, decimal dailyPrice) =>
        Days(start, end) * dailyPrice;

    public static bool Overlaps(
        DateOnly startA, DateOnly endA,
        DateOnly startB, DateOnly endB) =>
        startA < endB && endA > startB;
}