using CarRental.Api.Models;
using Microsoft.EntityFrameworkCore;

namespace CarRental.Api.Data;

public class CarRentalContext(DbContextOptions<CarRentalContext> options)
    : DbContext(options)
{
    public DbSet<Brand> Brands => Set<Brand>();
    public DbSet<Car> Cars => Set<Car>();
    public DbSet<User> Users => Set<User>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Car>()
            .Property(car => car.DailyPrice)
            .HasPrecision(10, 2);

        modelBuilder.Entity<User>(entity =>
        {
            entity.Property(u => u.FullName).HasMaxLength(100);
            entity.Property(u => u.Email).HasMaxLength(100);
            entity.Property(u => u.Role).HasMaxLength(20);
            entity.HasIndex(u => u.Email).IsUnique();
        });

        modelBuilder.Entity<Brand>().HasData(
            new Brand { Id = 1, Name = "Toyota" },
            new Brand { Id = 2, Name = "Hyundai" },
            new Brand { Id = 3, Name = "Kia" },
            new Brand { Id = 4, Name = "Mercedes" },
            new Brand { Id = 5, Name = "BMW" });
    }
}