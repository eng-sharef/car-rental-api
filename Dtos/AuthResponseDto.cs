namespace CarRental.Api.Dtos;

public record AuthResponseDto(
    string Token,
    DateTime ExpiresAt,
    string FullName,
    string Role
);