using System.ComponentModel.DataAnnotations;

namespace CarRental.Api.Dtos;

public record LoginDto(
    [Required] string Email,
    [Required] string Password
);