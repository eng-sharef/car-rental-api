namespace CarRental.Api.Models;

public class Car
{
    public int Id { get; set; }
    public required string Model { get; set; }
    public int Year { get; set; }
    public decimal DailyPrice { get; set; }
    public bool IsAvailable { get; set; } = true;
    public Brand? Brand { get; set; }
    public int BrandId { get; set; }
}