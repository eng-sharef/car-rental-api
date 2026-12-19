namespace CarRental.Api.Dtos;

public record AdminBookingDto(
    int Id,
    int CarId,
    string Car,
    string CustomerEmail,
    DateOnly StartDate,
    DateOnly EndDate,
    decimal TotalPrice,
    string Status
);