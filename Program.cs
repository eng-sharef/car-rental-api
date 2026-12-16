using CarRental.Api.Data;
using CarRental.Api.Endpoints;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddValidation();
builder.AddCarRentalDb();

var app = builder.Build();

app.MapGet("/", () => "Car Rental API is running");
app.MapCarsEndpoints();
app.MapBrandsEndpoints();

app.MigrateDb();

app.Run();