namespace CarRental.Api.Dtos;

public record BookingDto(
    int Id,
    int CarId,
    string Car,
    DateOnly StartDate,
    DateOnly EndDate,
    int Days,
    decimal TotalPrice,
    string Status
);