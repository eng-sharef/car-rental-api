using System.ComponentModel.DataAnnotations;

namespace CarRental.Api.Dtos;

public record CreateCarDto(
    [Required][StringLength(50)] string Model,
    [Range(1990, 2100)] int Year,
    [Range(1, 10000)] decimal DailyPrice,
    [Range(1, int.MaxValue)] int BrandId
);