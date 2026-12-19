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

    
     // GET /cars?search=&brandId=&minPrice=&maxPrice=&year=&available=&sortBy=&page=&pageSize=
        group.MapGet("/", async (
            CarRentalContext dbContext,
            string? search,
            int? brandId,
            decimal? minPrice,
            decimal? maxPrice,
            int? year,
            bool? available,
            string? sortBy,
            int page = 1,
            int pageSize = 10) =>
        {
            if (page < 1 || pageSize < 1 || pageSize > 50)
            {
                return Results.BadRequest("page must be at least 1, and pageSize must be between 1 and 50.");
            }

            if (minPrice.HasValue && maxPrice.HasValue && minPrice > maxPrice)
            {
                return Results.BadRequest("minPrice cannot be greater than maxPrice.");
            }

            var query = dbContext.Cars.AsNoTracking();

            if (!string.IsNullOrWhiteSpace(search))
            {
                query = query.Where(car =>
                    car.Model.Contains(search) || car.Brand!.Name.Contains(search));
            }

            if (brandId.HasValue)
            {
                query = query.Where(car => car.BrandId == brandId.Value);
            }

            if (minPrice.HasValue)
            {
                query = query.Where(car => car.DailyPrice >= minPrice.Value);
            }

            if (maxPrice.HasValue)
            {
                query = query.Where(car => car.DailyPrice <= maxPrice.Value);
            }

            if (year.HasValue)
            {
                query = query.Where(car => car.Year == year.Value);
            }

            if (available.HasValue)
            {
                query = query.Where(car => car.IsAvailable == available.Value);
            }

            query = sortBy?.ToLower() switch
            {
                "price" => query.OrderBy(car => car.DailyPrice),
                "price_desc" => query.OrderByDescending(car => car.DailyPrice),
                "year" => query.OrderBy(car => car.Year),
                "year_desc" => query.OrderByDescending(car => car.Year),
                _ => query.OrderBy(car => car.Id)
            };

            var totalCount = await query.CountAsync();

            var items = await query
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .Select(car => new CarSummaryDto(
                    car.Id,
                    car.Brand!.Name,
                    car.Model,
                    car.Year,
                    car.DailyPrice,
                    car.IsAvailable))
                .ToListAsync();

            return Results.Ok(new PagedResult<CarSummaryDto>(items, totalCount, page, pageSize));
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
                })
        .RequireAuthorization(policy => policy.RequireRole(Roles.Admin));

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
                })
        .RequireAuthorization(policy => policy.RequireRole(Roles.Admin));

               // DELETE /cars/1
        group.MapDelete("/{id}", async (int id, CarRentalContext dbContext) =>
        {
            var hasBookings = await dbContext.Bookings.AnyAsync(b => b.CarId == id);
            if (hasBookings)
            {
                return Results.Conflict("This car has bookings and cannot be deleted. Mark it as unavailable instead.");
            }

            await dbContext.Cars
                .Where(car => car.Id == id)
                .ExecuteDeleteAsync();

            return Results.NoContent();
        })
        .RequireAuthorization(policy => policy.RequireRole(Roles.Admin));
    }
}