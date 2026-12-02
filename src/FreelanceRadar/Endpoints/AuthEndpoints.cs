using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using System.Text.RegularExpressions;
using FreelanceRadar.Data;
using FreelanceRadar.Helpers;
using FreelanceRadar.Models;
using FreelanceRadar.Services;
using Microsoft.AspNetCore.Http.HttpResults;

namespace FreelanceRadar.Endpoints;

public record RegisterRequest(string? FullName, string? Email, string? Password, string? Country);
public record LoginRequest(string? Email, string? Password);

public static class AuthEndpoints
{
    public static IEndpointRouteBuilder MapAuthEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("api/auth").WithTags("Auth");

        group.MapPost("/register", Register);
        group.MapPost("/login", Login);

        AuthTokenEndpoints.Map(group);
        return app;
    }

    private static async Task<IResult> Register(
        RegisterRequest request,
        AppDbContext db,
        IPasswordHasher<User> hasher,
        IEmailSender emailSender,
        IConfiguration config)
    {
        var v = new FieldErrors();

        var fullName = v.Text("fullName", request.FullName, true, 100);
        if (fullName is { Length: < 2 })
            v.Add("fullName", "fullName must be at least 2 characters.");
        var country = v.Text("country", request.Country, false, 100);

        var emailInput = request.Email?.Trim();
        if (string.IsNullOrWhiteSpace(emailInput)
            || emailInput.Length > 254
            || emailInput.IndexOf('@') > 64
            || !Regex.IsMatch(emailInput, @"^[A-Za-z0-9._%+-]+@[A-Za-z0-9.-]+\.[A-Za-z]{2,}$"))
            v.Add("email", "A valid email is required.");

        if (string.IsNullOrEmpty(request.Password)
            || request.Password.Length is < 8 or > 128
            || !Regex.IsMatch(request.Password, @"^(?=.*[a-z])(?=.*[A-Z])(?=.*\d)(?=.*[^\w\s]).{8,}$"))
            v.Add("password", "Password must be 8-128 characters with uppercase, lowercase, a number, and a special character.");

        if (!string.IsNullOrEmpty(request.Password) && !string.IsNullOrWhiteSpace(emailInput))
        {
            var localPart = emailInput.Split('@')[0];
            if (localPart.Length > 0 && request.Password.Contains(localPart, StringComparison.OrdinalIgnoreCase))
                v.Add("password", "Password must not contain your email.");
        }
        
        if (v.HasErrors) return v.ToResult();

        var email = emailInput!.ToLowerInvariant();

        if (await db.Users.AnyAsync(u => u.Email == email))
            return Results.Problem(statusCode: StatusCodes.Status409Conflict, title: "Email is already registered.");

        var user = new User
        {
            Email = email,
            Profile = new FreelancerProfile { FullName = fullName!, Country = country }
        };

        user.PasswordHash = hasher.HashPassword(user, request.Password!);

        db.Users.Add(user);
        try
        {
            await db.SaveChangesAsync();
        }
        catch (DbUpdateException ex) when (ex.InnerException is Microsoft.Data.SqlClient.SqlException { Number: 2601 or 2627 })
        {
            return Results.Problem(statusCode: StatusCodes.Status409Conflict, title: "Email is already registered.");
        }

        await AuthTokenEndpoints.SendVerificationAsync(db, emailSender, config, user);  
        var completion = ProfileCompletion.Calculate(user.Profile, 0, false, 0, 0, 0, 0);

        return Results.Ok(new
        {
            user.Id,
            user.Email,
            FullName = user.Profile.FullName,
            user.IsEmailVerified,
            IsProfileCompleted = completion.IsCompleted,
            ProfileCompletionPercentage = completion.Percentage
        });
    }

    private static async Task<IResult> Login(
        LoginRequest request,
        AppDbContext db,
        IPasswordHasher<User> hasher,
        ITokenService tokens,
        HttpContext http)
    {
        var email = (request.Email ?? string.Empty).Trim().ToLowerInvariant();
        var user = await db.Users.FirstOrDefaultAsync(u => u.Email == email);

        if (user is null ||
            user.AccountStatus == AccountStatus.Deleted ||
            hasher.VerifyHashedPassword(user, user.PasswordHash, request.Password ?? string.Empty)
                == PasswordVerificationResult.Failed)
        {
            return Results.Problem(statusCode: StatusCodes.Status401Unauthorized, title: "Invalid email or password.");
        }

        if (user.AccountStatus != AccountStatus.Active)
            return Results.Problem(statusCode: StatusCodes.Status403Forbidden, title: "Account is not active.");

        user.LastLoginAt = DateTime.UtcNow;
        await db.SaveChangesAsync();

        var (token, expiresAt) = tokens.CreateToken(user);
        var (refreshToken, refreshExpiresAt) = await AuthTokenEndpoints.CreateRefreshTokenAsync(
            db, user.Id, http.Connection.RemoteIpAddress?.ToString());
    
        return Results.Ok(new { token, expiresAt, refreshToken, refreshTokenExpiresAt = refreshExpiresAt });
    }
}
