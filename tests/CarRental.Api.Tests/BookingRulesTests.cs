using CarRental.Api.Services;

namespace CarRental.Api.Tests;

public class BookingRulesTests
{
    static readonly DateOnly Today = new(2027, 1, 1);

    [Fact]
    public void Validate_ReturnsNull_ForValidRange()
    {
        var error = BookingRules.Validate(
            new DateOnly(2027, 1, 10), new DateOnly(2027, 1, 15), Today);

        Assert.Null(error);
    }

    [Fact]
    public void Validate_AllowsStartingToday()
    {
        var error = BookingRules.Validate(Today, Today.AddDays(2), Today);

        Assert.Null(error);
    }

    [Fact]
    public void Validate_Rejects_StartDateInThePast()
    {
        var error = BookingRules.Validate(
            new DateOnly(2026, 12, 30), new DateOnly(2027, 1, 3), Today);

        Assert.NotNull(error);
    }

    [Theory]
    [InlineData(15, 15)]
    [InlineData(15, 10)]
    public void Validate_Rejects_EndDateNotAfterStartDate(int startDay, int endDay)
    {
        var error = BookingRules.Validate(
            new DateOnly(2027, 1, startDay), new DateOnly(2027, 1, endDay), Today);

        Assert.NotNull(error);
    }

    [Fact]
    public void Validate_Allows_ExactlyMaxRentalDays()
    {
        var start = new DateOnly(2027, 1, 10);

        var error = BookingRules.Validate(
            start, start.AddDays(BookingRules.MaxRentalDays), Today);

        Assert.Null(error);
    }

    [Fact]
    public void Validate_Rejects_MoreThanMaxRentalDays()
    {
        var start = new DateOnly(2027, 1, 10);

        var error = BookingRules.Validate(
            start, start.AddDays(BookingRules.MaxRentalDays + 1), Today);

        Assert.NotNull(error);
    }

    [Fact]
    public void CalculateTotal_MultipliesDaysByDailyPrice()
    {
        var total = BookingRules.CalculateTotal(
            new DateOnly(2027, 1, 10), new DateOnly(2027, 1, 15), 35m);

        Assert.Equal(175m, total);
    }

    [Theory]
    [InlineData(10, 15, 12, 18, true)]   // partial overlap
    [InlineData(10, 20, 12, 14, true)]   // one inside the other
    [InlineData(10, 15, 10, 15, true)]   // identical period
    [InlineData(10, 15, 15, 20, false)]  // starts on the return day
    [InlineData(10, 15, 5, 10, false)]   // ends on the start day
    [InlineData(10, 15, 16, 20, false)]  // completely separate
    public void Overlaps_FollowsTheReturnDayRule(
        int startA, int endA, int startB, int endB, bool expected)
    {
        var result = BookingRules.Overlaps(
            new DateOnly(2027, 1, startA), new DateOnly(2027, 1, endA),
            new DateOnly(2027, 1, startB), new DateOnly(2027, 1, endB));

        Assert.Equal(expected, result);
    }
}