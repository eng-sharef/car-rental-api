using System.ComponentModel.DataAnnotations;

namespace CarRental.Api.Dtos;

public record UpdateCarDto(
    [Required][StringLength(50)] string Model,
    [Range(1990, 2100)] int Year,
    [Range(1, 10000)] decimal DailyPrice,
    bool IsAvailable,
    [Range(1, int.MaxValue)] int BrandId
);