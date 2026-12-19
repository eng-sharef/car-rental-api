using System.ComponentModel.DataAnnotations;

namespace CarRental.Api.Dtos;

public record CreateBookingDto(
    [Range(1, int.MaxValue)] int CarId,
    DateOnly StartDate,
    DateOnly EndDate
);