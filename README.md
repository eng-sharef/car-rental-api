# Car Rental API
![CI](https://github.com/eng-sharef/car-rental-api/actions/workflows/ci.yml/badge.svg)

A REST API for a car rental service, built with **ASP.NET Core**, **Entity Framework Core**, and **SQL Server**. It supports browsing and filtering cars, user registration and login with **JWT**, role-based access (Admin / Customer), and a booking system with date-overlap protection and automatic pricing.

## Features

- **Authentication and authorization**
  - Register and log in; passwords are stored as salted hashes (ASP.NET Core `PasswordHasher`), never as plain text.
  - JWT bearer tokens with issuer, audience, signature, and lifetime validation.
  - Two roles: `Admin` and `Customer`. Public registration always creates a `Customer`.
- **Cars**
  - Public browsing with search, filters, sorting, and pagination.
  - Admin-only create, update, and delete.
- **Bookings**
  - Customers book cars for a date range and manage their own bookings.
  - Overlapping bookings for the same car are rejected.
  - The total price is calculated on the server and stored with the booking.
  - Cancelling a booking keeps its record (status changes to `Cancelled`).
- **Validation** with data annotations on all request DTOs, plus business-rule checks in the endpoints.
- **EF Core migrations** are applied automatically on startup, and the first admin account is seeded from configuration.

## Tech Stack

| Area | Technology |
|---|---|
| Framework | ASP.NET Core Minimal APIs (.NET 11) |
| Language | C# |
| Database | SQL Server (SQL Server Express for local development) |
| ORM | Entity Framework Core (code-first migrations) |
| Auth | JWT Bearer, ASP.NET Core `PasswordHasher` |
| Secrets | .NET User Secrets (local development) |

## Getting Started

### Prerequisites

- [.NET SDK 11](https://dotnet.microsoft.com/download)
- SQL Server Express (or any SQL Server instance)
- The `dotnet-ef` tool (only needed if you add new migrations): `dotnet tool install --global dotnet-ef`

### 1. Clone the repository

```bash
git clone https://github.com/eng-sharef/car-rental-api.git
cd car-rental-api
```

### 2. Configure the database

The default connection string in `appsettings.json` targets a local SQL Server Express instance:

```json
"ConnectionStrings": {
  "CarRental": "Server=localhost\\SQLEXPRESS;Database=CarRentalDb;Trusted_Connection=True;TrustServerCertificate=True;"
}
```

Change it if your SQL Server instance has a different name. The `CarRentalDb` database is created automatically.

### 3. Set the required secrets

Secrets are **not** stored in the repository. Set them with User Secrets:

```bash
dotnet user-secrets init
dotnet user-secrets set "Jwt:Key" "<a-long-random-string-of-at-least-32-characters>"
dotnet user-secrets set "Admin:Password" "<a-strong-admin-password>"
```

The admin email comes from `appsettings.json` (`Admin:Email`, default `admin@carrental.local`). The admin account is created on the first run if it does not exist.

### 4. Run

```bash
dotnet run
```

On startup the app applies all migrations, seeds the car brands and the admin account, and listens on the address printed in the console (by default `http://localhost:5249`).

## API Overview

### Auth

| Method | Endpoint | Access | Description |
|---|---|---|---|
| POST | `/auth/register` | Public | Create a customer account and receive a token |
| POST | `/auth/login` | Public | Log in and receive a token |
| GET | `/auth/me` | Authenticated | Current user info from the token |

### Brands

| Method | Endpoint | Access | Description |
|---|---|---|---|
| GET | `/brands` | Public | List all brands |

### Cars

| Method | Endpoint | Access | Description |
|---|---|---|---|
| GET | `/cars` | Public | Search, filter, sort, and paginate cars |
| GET | `/cars/{id}` | Public | Get one car |
| POST | `/cars` | Admin | Add a car |
| PUT | `/cars/{id}` | Admin | Update a car |
| DELETE | `/cars/{id}` | Admin | Delete a car (blocked if it has bookings) |

**Query parameters for `GET /cars`**

| Parameter | Description |
|---|---|
| `search` | Matches model or brand name |
| `brandId` | Filter by brand |
| `minPrice`, `maxPrice` | Daily price range |
| `year` | Exact model year |
| `available` | `true` or `false` |
| `sortBy` | `price`, `price_desc`, `year`, `year_desc` (default: by id) |
| `page`, `pageSize` | Pagination (`page` starts at 1, `pageSize` is 1 to 50, default 10) |

Example:

```
GET /cars?search=cor&maxPrice=50&available=true&sortBy=price&page=1&pageSize=5
```

The response includes the items plus `totalCount`, `page`, `pageSize`, and `totalPages`.

### Bookings

All booking endpoints require authentication.

| Method | Endpoint | Access | Description |
|---|---|---|---|
| POST | `/bookings` | Authenticated | Book a car for a date range |
| GET | `/bookings/my` | Authenticated | List my bookings |
| GET | `/bookings/{id}` | Owner or Admin | Get one booking |
| DELETE | `/bookings/{id}` | Owner or Admin | Cancel a booking |
| GET | `/bookings?carId=` | Admin | List all bookings, optionally for one car |

## Booking Rules

- The start date cannot be in the past, and the end date must be after the start date.
- The maximum rental period is 30 days.
- The car must exist and be marked as available.
- A car cannot be booked if a confirmed booking overlaps the requested dates. The end date is the return day, so a booking that ends on the 15th and another that starts on the 15th do not overlap.
- Total price = number of days x the car's daily price, calculated by the server and stored with the booking, so later price changes do not affect existing bookings.
- Customers can cancel only before the booking starts. Admins can cancel at any time.
- A car that has bookings cannot be deleted. Mark it as unavailable instead.
- The booking owner always comes from the JWT, never from the request body.

## Security Notes

- Passwords are hashed with a per-user salt; they are never stored or logged in plain text.
- Login returns the same `401` response for an unknown email and a wrong password.
- Role assignment is server-side only; clients cannot choose their own role.
- Secrets (`Jwt:Key`, `Admin:Password`) are kept out of source control.

## Testing the API

The repository includes ready-to-run HTTP request files: `auth.http`, `cars.http`, and `bookings.http`. Open them in VS Code with the **REST Client** extension and click "Send Request". Run the login requests first, because later requests reuse the returned tokens.

## Run with Docker

Requires Docker Desktop.

1. Copy `.env.example` to `.env` and fill in the values:
   - `SA_PASSWORD`: a strong SQL Server password
   - `JWT_KEY`: a random string of at least 32 characters
   - `ADMIN_PASSWORD`: the password for the seeded admin account
2. Start everything:
   ```bash
   docker compose up --build
   ```
3. The API is available at `http://localhost:8080`.

The database data is kept in a Docker volume. Use `docker compose down -v` to reset it.
## Project Structure

```
CarRental.Api/
  Data/          DbContext, migrations, startup helpers (migrate + seed)
  Dtos/          Request and response contracts
  Endpoints/     Minimal API endpoint groups (Auth, Brands, Cars, Bookings)
  Models/        Entities (Brand, Car, User, Booking) and enums
  Services/      TokenService (JWT creation)
  Program.cs     Service registration and app pipeline
  *.http         Sample requests
```

## Roadmap

- Global error handling with ProblemDetails responses
- Automated tests (xUnit) for booking rules and endpoints
- Safe handling of simultaneous bookings (database transaction or constraint)
- React front end

## Author

**Sharef Saffour** | Software Engineer | [LinkedIn](https://www.linkedin.com/in/sharef-saffour-99750b368/) | [GitHub](https://github.com/eng-sharef)