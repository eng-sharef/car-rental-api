using CarRental.Api.Models;
using CarRental.Api.Services;
using Microsoft.Extensions.Configuration;
using Microsoft.IdentityModel.JsonWebTokens;

namespace CarRental.Api.Tests;

public class TokenServiceTests
{
    static TokenService CreateService()
    {
        var config = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Jwt:Key"] = "unit-test-secret-key-that-is-long-enough-1234567890",
                ["Jwt:Issuer"] = "test-issuer",
                ["Jwt:Audience"] = "test-audience"
            })
            .Build();

        return new TokenService(config);
    }

    [Fact]
    public void CreateToken_ContainsUserDataAndConfiguredIssuer()
    {
        var user = new User
        {
            Id = 7,
            FullName = "Test User",
            Email = "test@test.com",
            PasswordHash = "hash",
            Role = Roles.Admin
        };

        var (token, expiresAt) = CreateService().CreateToken(user);
        var jwt = new JsonWebTokenHandler().ReadJsonWebToken(token);

        Assert.Equal("test-issuer", jwt.Issuer);
        Assert.Contains(jwt.Claims, c => c.Value == Roles.Admin);
        Assert.Contains(jwt.Claims, c => c.Value == "test@test.com");
        Assert.True(expiresAt > DateTime.UtcNow);
    }

    [Fact]
    public void CreateToken_DoesNotContainThePasswordHash()
    {
        var user = new User
        {
            Id = 1,
            FullName = "Test User",
            Email = "test@test.com",
            PasswordHash = "secret-hash-value",
            Role = Roles.Customer
        };

        var (token, _) = CreateService().CreateToken(user);
        var jwt = new JsonWebTokenHandler().ReadJsonWebToken(token);

        Assert.DoesNotContain(jwt.Claims, c => c.Value == "secret-hash-value");
    }
}