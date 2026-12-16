using CarRental.Api.Data;
using CarRental.Api.Dtos;
using Microsoft.EntityFrameworkCore;

namespace CarRental.Api.Endpoints;

public static class BrandsEndpoints
{
    public static void MapBrandsEndpoints(this WebApplication app)
    {
        var group = app.MapGroup("/brands");

        // GET /brands
        group.MapGet("/", async (CarRentalContext dbContext) =>
        {
            var brands = await dbContext.Brands
                .AsNoTracking()
                .Select(brand => new BrandDto(brand.Id, brand.Name))
                .ToListAsync();

            return Results.Ok(brands);
        });
    }
}