namespace CarRental.Api.Dtos;

public record CarSummaryDto(
    int Id,
    string Brand,
    string Model,
    int Year,
    decimal DailyPrice,
    bool IsAvailable
);