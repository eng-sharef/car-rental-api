using System.Security.Claims;
using CarRental.Api.Data;
using CarRental.Api.Dtos;
using CarRental.Api.Models;
using Microsoft.EntityFrameworkCore;

namespace CarRental.Api.Endpoints;

public static class BookingsEndpoints
{
    const string GetBookingEndpointName = "GetBooking";
    const int MaxRentalDays = 30;

    public static void MapBookingsEndpoints(this WebApplication app)
    {
        var group = app.MapGroup("/bookings").RequireAuthorization();

        // POST /bookings
        group.MapPost("/", async (
            CreateBookingDto dto,
            ClaimsPrincipal principal,
            CarRentalContext dbContext) =>
        {
            if (!TryGetUserId(principal, out var userId))
            {
                return Results.Unauthorized();
            }

            var today = DateOnly.FromDateTime(DateTime.UtcNow);

            if (dto.StartDate < today)
            {
                return Results.BadRequest("Start date cannot be in the past.");
            }

            if (dto.EndDate <= dto.StartDate)
            {
                return Results.BadRequest("End date must be after start date.");
            }

            var days = dto.EndDate.DayNumber - dto.StartDate.DayNumber;
            if (days > MaxRentalDays)
            {
                return Results.BadRequest($"Maximum rental period is {MaxRentalDays} days.");
            }

            var car = await dbContext.Cars
                .Include(c => c.Brand)
                .FirstOrDefaultAsync(c => c.Id == dto.CarId);

            if (car is null)
            {
                return Results.NotFound("Car not found.");
            }

            if (!car.IsAvailable)
            {
                return Results.Conflict("This car is not available for rent.");
            }

            var hasOverlap = await dbContext.Bookings.AnyAsync(b =>
                b.CarId == dto.CarId &&
                b.Status == BookingStatus.Confirmed &&
                b.StartDate < dto.EndDate &&
                b.EndDate > dto.StartDate);

            if (hasOverlap)
            {
                return Results.Conflict("The car is already booked for part of this period.");
            }

            var booking = new Booking
            {
                Car = car,
                UserId = userId,
                StartDate = dto.StartDate,
                EndDate = dto.EndDate,
                TotalPrice = days * car.DailyPrice,
                Status = BookingStatus.Confirmed
            };

            dbContext.Bookings.Add(booking);
            await dbContext.SaveChangesAsync();

            return Results.CreatedAtRoute(
                GetBookingEndpointName,
                new { id = booking.Id },
                ToDto(booking));
        });

        // GET /bookings/my
        group.MapGet("/my", async (ClaimsPrincipal principal, CarRentalContext dbContext) =>
        {
            if (!TryGetUserId(principal, out var userId))
            {
                return Results.Unauthorized();
            }

            var bookings = await dbContext.Bookings
                .AsNoTracking()
                .Include(b => b.Car)
                    .ThenInclude(c => c!.Brand)
                .Where(b => b.UserId == userId)
                .OrderByDescending(b => b.StartDate)
                .ToListAsync();

            return Results.Ok(bookings.Select(ToDto));
        });

        // GET /bookings/1  (owner or admin)
        group.MapGet("/{id}", async (int id, ClaimsPrincipal principal, CarRentalContext dbContext) =>
        {
            if (!TryGetUserId(principal, out var userId))
            {
                return Results.Unauthorized();
            }

            var booking = await dbContext.Bookings
                .AsNoTracking()
                .Include(b => b.Car)
                    .ThenInclude(c => c!.Brand)
                .FirstOrDefaultAsync(b => b.Id == id);

            if (booking is null || !CanAccess(booking, userId, principal))
            {
                return Results.NotFound();
            }

            return Results.Ok(ToDto(booking));
        })
        .WithName(GetBookingEndpointName);

        // DELETE /bookings/1  (cancel: owner or admin)
        group.MapDelete("/{id}", async (int id, ClaimsPrincipal principal, CarRentalContext dbContext) =>
        {
            if (!TryGetUserId(principal, out var userId))
            {
                return Results.Unauthorized();
            }

            var booking = await dbContext.Bookings.FirstOrDefaultAsync(b => b.Id == id);

            if (booking is null || !CanAccess(booking, userId, principal))
            {
                return Results.NotFound();
            }

            if (booking.Status == BookingStatus.Cancelled)
            {
                return Results.NoContent();
            }

            var today = DateOnly.FromDateTime(DateTime.UtcNow);
            if (booking.StartDate <= today && !principal.IsInRole(Roles.Admin))
            {
                return Results.BadRequest("A booking that has already started cannot be cancelled.");
            }

            booking.Status = BookingStatus.Cancelled;
            await dbContext.SaveChangesAsync();

            return Results.NoContent();
        });

        // GET /bookings?carId=  (admin only)
        group.MapGet("/", async (int? carId, CarRentalContext dbContext) =>
        {
            var query = dbContext.Bookings.AsNoTracking();

            if (carId.HasValue)
            {
                query = query.Where(b => b.CarId == carId.Value);
            }

            var bookings = await query
                .OrderByDescending(b => b.StartDate)
                .Select(b => new AdminBookingDto(
                    b.Id,
                    b.CarId,
                    b.Car!.Brand!.Name + " " + b.Car.Model,
                    b.User!.Email,
                    b.StartDate,
                    b.EndDate,
                    b.TotalPrice,
                    b.Status.ToString()))
                .ToListAsync();

            return Results.Ok(bookings);
        })
        .RequireAuthorization(policy => policy.RequireRole(Roles.Admin));
    }

    static bool TryGetUserId(ClaimsPrincipal principal, out int userId) =>
        int.TryParse(principal.FindFirstValue(ClaimTypes.NameIdentifier), out userId);

    static bool CanAccess(Booking booking, int userId, ClaimsPrincipal principal) =>
        booking.UserId == userId || principal.IsInRole(Roles.Admin);

    static BookingDto ToDto(Booking booking) => new(
        booking.Id,
        booking.CarId,
        $"{booking.Car!.Brand!.Name} {booking.Car.Model}",
        booking.StartDate,
        booking.EndDate,
        booking.EndDate.DayNumber - booking.StartDate.DayNumber,
        booking.TotalPrice,
        booking.Status.ToString());
}