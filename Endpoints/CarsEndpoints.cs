using CarRental.Api.Data;
using CarRental.Api.Dtos;
using CarRental.Api.Models;
using Microsoft.EntityFrameworkCore;

namespace CarRental.Api.Endpoints;

public static class CarsEndpoints
{
    const string GetCarEndpointName = "GetCar";

    public static void MapCarsEndpoints(this WebApplication app)
    {
        var group = app.MapGroup("/cars");

        // GET /cars
        group.MapGet("/", async (CarRentalContext dbContext) =>
        {
            var cars = await dbContext.Cars
                .AsNoTracking()
                .Select(car => new CarSummaryDto(
                    car.Id,
                    car.Brand!.Name,
                    car.Model,
                    car.Year,
                    car.DailyPrice,
                    car.IsAvailable))
                .ToListAsync();

            return Results.Ok(cars);
        });

        // GET /cars/1
        group.MapGet("/{id}", async (int id, CarRentalContext dbContext) =>
        {
            var car = await dbContext.Cars.FindAsync(id);

            return car is null
                ? Results.NotFound()
                : Results.Ok(new CarDetailsDto(
                    car.Id,
                    car.Model,
                    car.Year,
                    car.DailyPrice,
                    car.IsAvailable,
                    car.BrandId));
        })
        .WithName(GetCarEndpointName);

        // POST /cars
        group.MapPost("/", async (CreateCarDto newCar, CarRentalContext dbContext) =>
        {
            var brandExists = await dbContext.Brands.AnyAsync(b => b.Id == newCar.BrandId);
            if (!brandExists)
            {
                return Results.BadRequest("Brand does not exist.");
            }

            Car car = new()
            {
                Model = newCar.Model,
                Year = newCar.Year,
                DailyPrice = newCar.DailyPrice,
                BrandId = newCar.BrandId
            };

            dbContext.Cars.Add(car);
            await dbContext.SaveChangesAsync();

            var carDto = new CarDetailsDto(
                car.Id,
                car.Model,
                car.Year,
                car.DailyPrice,
                car.IsAvailable,
                car.BrandId);

            return Results.CreatedAtRoute(
                GetCarEndpointName,
                new { id = carDto.Id },
                carDto);
        });

        // PUT /cars/1
        group.MapPut("/{id}", async (int id, UpdateCarDto updateCar, CarRentalContext dbContext) =>
        {
            var existingCar = await dbContext.Cars.FindAsync(id);
            if (existingCar is null)
            {
                return Results.NotFound();
            }

            var brandExists = await dbContext.Brands.AnyAsync(b => b.Id == updateCar.BrandId);
            if (!brandExists)
            {
                return Results.BadRequest("Brand does not exist.");
            }

            existingCar.Model = updateCar.Model;
            existingCar.Year = updateCar.Year;
            existingCar.DailyPrice = updateCar.DailyPrice;
            existingCar.IsAvailable = updateCar.IsAvailable;
            existingCar.BrandId = updateCar.BrandId;

            await dbContext.SaveChangesAsync();

            return Results.NoContent();
        });

        // DELETE /cars/1
        group.MapDelete("/{id}", async (int id, CarRentalContext dbContext) =>
        {
            await dbContext.Cars
                .Where(car => car.Id == id)
                .ExecuteDeleteAsync();

            return Results.NoContent();
        });
    }
}