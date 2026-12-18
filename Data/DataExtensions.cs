using CarRental.Api.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace CarRental.Api.Data;

public static class DataExtensions
{
    public static void AddCarRentalDb(this WebApplicationBuilder builder)
    {
        var connString = builder.Configuration.GetConnectionString("CarRental");

        builder.Services.AddSqlServer<CarRentalContext>(connString);
    }

    public static void MigrateDb(this WebApplication app)
    {
        using var scope = app.Services.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<CarRentalContext>();
        dbContext.Database.Migrate();

        SeedAdmin(scope.ServiceProvider, app.Configuration);
    }

    static void SeedAdmin(IServiceProvider services, IConfiguration config)
    {
        var email = config["Admin:Email"];
        var password = config["Admin:Password"];

        if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(password))
        {
            return;
        }

        email = email.Trim().ToLowerInvariant();

        var dbContext = services.GetRequiredService<CarRentalContext>();
        if (dbContext.Users.Any(u => u.Email == email))
        {
            return;
        }

        var hasher = services.GetRequiredService<IPasswordHasher<User>>();
        var admin = new User
        {
            FullName = "Admin",
            Email = email,
            PasswordHash = string.Empty,
            Role = Roles.Admin
        };
        admin.PasswordHash = hasher.HashPassword(admin, password);

        dbContext.Users.Add(admin);
        dbContext.SaveChanges();
    }
}