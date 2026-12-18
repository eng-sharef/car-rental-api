using System.ComponentModel.DataAnnotations;

namespace CarRental.Api.Dtos;

public record RegisterDto(
    [Required][StringLength(100)] string FullName,
    [Required][EmailAddress][StringLength(100)] string Email,
    [Required][StringLength(100, MinimumLength = 8)] string Password
);