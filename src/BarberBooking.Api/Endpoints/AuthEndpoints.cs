using System.Security.Claims;
using System.Text;
using BarberBooking.Api.Data;
using BarberBooking.Core.Entities;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;

namespace BarberBooking.Api.Endpoints;

public record LoginRequest(string Email, string Password);
public record LoginResponse(string Token, string ShopName, string ShopSlug, DateTimeOffset ExpiresAt);

public static class AuthEndpoints
{
    public static void MapAuthEndpoints(this IEndpointRouteBuilder app) =>
        app.MapPost("/api/auth/login", Login);

    private static async Task<IResult> Login(
        LoginRequest req, AppDbContext db, IPasswordHasher<StaffUser> hasher, IConfiguration config, TimeProvider clock)
    {
        var email = req.Email.Trim().ToLowerInvariant();
        var user = await db.StaffUsers.FirstOrDefaultAsync(u => u.Email == email);

        if (user is null ||
            hasher.VerifyHashedPassword(user, user.PasswordHash, req.Password) == PasswordVerificationResult.Failed)
            return Results.Unauthorized();

        var shop = await db.Shops.AsNoTracking().FirstAsync(s => s.Id == user.ShopId);
        var expires = clock.GetUtcNow().AddHours(12);

        var token = new JsonWebTokenHandler().CreateToken(new SecurityTokenDescriptor
        {
            Subject = new ClaimsIdentity(
            [
                new Claim("sub", user.Id.ToString()),
                new Claim("shop_id", user.ShopId.ToString()),
                new Claim("role", user.Role.ToString())
            ]),
            Issuer = config["Jwt:Issuer"],
            Audience = config["Jwt:Audience"],
            Expires = expires.UtcDateTime,
            SigningCredentials = new SigningCredentials(JwtKey(config), SecurityAlgorithms.HmacSha256)
        });

        return Results.Ok(new LoginResponse(token, shop.Name, shop.Slug, expires));
    }

    public static SymmetricSecurityKey JwtKey(IConfiguration config) =>
        new(Encoding.UTF8.GetBytes(config["Jwt:Key"]
            ?? throw new InvalidOperationException("Jwt:Key fehlt (User Secrets).")));
}
