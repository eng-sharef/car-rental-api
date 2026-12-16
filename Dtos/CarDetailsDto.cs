namespace CarRental.Api.Dtos;

public record CarDetailsDto(
    int Id,
    string Model,
    int Year,
    decimal DailyPrice,
    bool IsAvailable,
    int BrandId
);