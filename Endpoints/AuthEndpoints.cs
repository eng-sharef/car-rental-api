using System.Security.Claims;
using CarRental.Api.Data;
using CarRental.Api.Dtos;
using CarRental.Api.Models;
using CarRental.Api.Services;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace CarRental.Api.Endpoints;

public static class AuthEndpoints
{
    public static void MapAuthEndpoints(this WebApplication app)
    {
        var group = app.MapGroup("/auth");

        // POST /auth/register
        group.MapPost("/register", async (
            RegisterDto dto,
            CarRentalContext dbContext,
            IPasswordHasher<User> hasher,
            TokenService tokenService) =>
        {
            var email = dto.Email.Trim().ToLowerInvariant();

            if (await dbContext.Users.AnyAsync(u => u.Email == email))
            {
                return Results.Conflict("Email is already registered.");
            }

            var user = new User
            {
                FullName = dto.FullName.Trim(),
                Email = email,
                PasswordHash = string.Empty,
                Role = Roles.Customer
            };
            user.PasswordHash = hasher.HashPassword(user, dto.Password);

            dbContext.Users.Add(user);
            await dbContext.SaveChangesAsync();

            var (token, expiresAt) = tokenService.CreateToken(user);
            return Results.Ok(new AuthResponseDto(token, expiresAt, user.FullName, user.Role));
        });

        // POST /auth/login
        group.MapPost("/login", async (
            LoginDto dto,
            CarRentalContext dbContext,
            IPasswordHasher<User> hasher,
            TokenService tokenService) =>
        {
            var email = dto.Email.Trim().ToLowerInvariant();
            var user = await dbContext.Users.FirstOrDefaultAsync(u => u.Email == email);

            if (user is null ||
                hasher.VerifyHashedPassword(user, user.PasswordHash, dto.Password)
                    == PasswordVerificationResult.Failed)
            {
                return Results.Unauthorized();
            }

            var (token, expiresAt) = tokenService.CreateToken(user);
            return Results.Ok(new AuthResponseDto(token, expiresAt, user.FullName, user.Role));
        });

        // GET /auth/me
        group.MapGet("/me", (ClaimsPrincipal principal) =>
            Results.Ok(new UserInfoDto(
                principal.FindFirstValue(ClaimTypes.NameIdentifier) ?? "",
                principal.FindFirstValue(ClaimTypes.Name) ?? "",
                principal.FindFirstValue(ClaimTypes.Email) ?? "",
                principal.FindFirstValue(ClaimTypes.Role) ?? "")))
            .RequireAuthorization();
    }
}