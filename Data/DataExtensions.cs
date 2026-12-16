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
    }
}