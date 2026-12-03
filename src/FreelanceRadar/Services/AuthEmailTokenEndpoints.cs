using System.Security.Claims;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using FreelanceRadar.Data;
using FreelanceRadar.Helpers;
using FreelanceRadar.Models;
using FreelanceRadar.Services;

namespace FreelanceRadar.Endpoints;

public record VerifyEmailRequest(string? Token);
public record ResendVerificationRequest(string? Email);
public record ForgotPasswordRequest(string? Email);
public record ResetPasswordRequest(string? Token, string? NewPassword);
public record RefreshRequest(string? RefreshToken);

public static class AuthTokenEndpoints
{
    private const int RefreshDays = 7;
    private const int VerificationHours = 24;
    private const int ResetHours = 1;

    public static void Map(RouteGroupBuilder group)
    {
        group.MapPost("/verify-email", VerifyEmail);
        group.MapPost("/resend-verification", ResendVerification);
        group.MapPost("/forgot-password", ForgotPassword);
        group.MapPost("/reset-password", ResetPassword);
        group.MapPost("/refresh", Refresh);
        group.MapPost("/logout", Logout).RequireAuthorization(Policies.AuthenticatedUser);
    }

    public static async Task<(string Raw, DateTime ExpiresAt)> CreateRefreshTokenAsync(
        AppDbContext db, Guid userId, string? ip)
    {
        var raw = TokenSecurity.Generate();
        var expiresAt = DateTime.UtcNow.AddDays(RefreshDays);
        db.RefreshTokens.Add(new RefreshToken
        {
            UserId = userId,
            TokenHash = TokenSecurity.Hash(raw),
            ExpiresAt = expiresAt,
            CreatedByIp = ip
        });
        await db.SaveChangesAsync();
        return (raw, expiresAt);
    }

    public static async Task SendVerificationAsync(
        AppDbContext db, IEmailSender sender, IConfiguration config, User user)
    {
        var raw = TokenSecurity.Generate();
        db.EmailVerificationTokens.Add(new EmailVerificationToken
        {
            UserId = user.Id,
            TokenHash = TokenSecurity.Hash(raw),
            ExpiresAt = DateTime.UtcNow.AddHours(VerificationHours)
        });
        await db.SaveChangesAsync();

        var baseUrl = config["App:FrontendUrl"] ?? "http://localhost:3000";
        await sender.SendAsync(user.Email, "Verify your email",
            $"{baseUrl}/verify-email?token={raw}");
    }

    private static async Task<IResult> VerifyEmail(VerifyEmailRequest request, AppDbContext db)
    {
        if (string.IsNullOrWhiteSpace(request.Token))
            return Results.Problem(statusCode: StatusCodes.Status400BadRequest, title: "Invalid or expired token.");

        var hash = TokenSecurity.Hash(request.Token.Trim());
        var token = await db.EmailVerificationTokens
            .Include(t => t.User)
            .FirstOrDefaultAsync(t => t.TokenHash == hash);

        if (token is null || !token.IsActive)
            return Results.Problem(statusCode: StatusCodes.Status400BadRequest, title: "Invalid or expired token.");

        token.UsedAt = DateTime.UtcNow;
        token.User.IsEmailVerified = true;
        await db.SaveChangesAsync();

        return Results.Ok(new { message = "Email verified." });
    }

    private static async Task<IResult> ResendVerification(
        ResendVerificationRequest request, AppDbContext db, IEmailSender sender, IConfiguration config)
    {
        var email = (request.Email ?? string.Empty).Trim().ToLowerInvariant();
        var user = await db.Users.FirstOrDefaultAsync(u => u.Email == email);

        if (user is not null && !user.IsEmailVerified && user.AccountStatus == AccountStatus.Active)
        {
            var old = await db.EmailVerificationTokens
                .Where(t => t.UserId == user.Id && t.UsedAt == null)
                .ToListAsync();
            foreach (var t in old) t.UsedAt = DateTime.UtcNow;
            await db.SaveChangesAsync();

            await SendVerificationAsync(db, sender, config, user);
        }

        return Results.Ok(new { message = "If the account exists and is not verified, an email was sent." });
    }

    private static async Task<IResult> ForgotPassword(
        ForgotPasswordRequest request, AppDbContext db, IEmailSender sender, IConfiguration config)
    {
        var email = (request.Email ?? string.Empty).Trim().ToLowerInvariant();
        var user = await db.Users.FirstOrDefaultAsync(u => u.Email == email);

        if (user is not null && user.AccountStatus == AccountStatus.Active)
        {
            var old = await db.PasswordResetTokens
                .Where(t => t.UserId == user.Id && t.UsedAt == null)
                .ToListAsync();
            foreach (var t in old) t.UsedAt = DateTime.UtcNow;

            var raw = TokenSecurity.Generate();
            db.PasswordResetTokens.Add(new PasswordResetToken
            {
                UserId = user.Id,
                TokenHash = TokenSecurity.Hash(raw),
                ExpiresAt = DateTime.UtcNow.AddHours(ResetHours)
            });
            await db.SaveChangesAsync();

            var baseUrl = config["App:FrontendUrl"] ?? "http://localhost:3000";
            await sender.SendAsync(user.Email, "Reset your password",
                $"{baseUrl}/reset-password?token={raw}");
        }

        return Results.Ok(new { message = "If the account exists, a reset email was sent." });
    }

    private static async Task<IResult> ResetPassword(
        ResetPasswordRequest request, AppDbContext db, IPasswordHasher<User> hasher)
    {
        var v = new FieldErrors();

        if (string.IsNullOrWhiteSpace(request.Token))
            v.Add("token", "token is required.");

        if (string.IsNullOrEmpty(request.NewPassword)
            || request.NewPassword.Length is < 8 or > 128
            || !Regex.IsMatch(request.NewPassword, @"^(?=.*[a-z])(?=.*[A-Z])(?=.*\d)(?=.*[^\w\s]).{8,}$"))
            v.Add("newPassword", "Password must be 8-128 characters with uppercase, lowercase, a number, and a special character.");

        if (v.HasErrors) return v.ToResult();

        var hash = TokenSecurity.Hash(request.Token!.Trim());
        var token = await db.PasswordResetTokens
            .Include(t => t.User)
            .FirstOrDefaultAsync(t => t.TokenHash == hash);

        if (token is null || !token.IsActive)
            return Results.Problem(statusCode: StatusCodes.Status400BadRequest, title: "Invalid or expired token.");

        var user = token.User;
        var localPart = user.Email.Split('@')[0];
        if (localPart.Length > 0 && request.NewPassword!.Contains(localPart, StringComparison.OrdinalIgnoreCase))
        {
            v.Add("newPassword", "Password must not contain your email.");
            return v.ToResult();
        }

        user.PasswordHash = hasher.HashPassword(user, request.NewPassword!);
        token.UsedAt = DateTime.UtcNow;

        var active = await db.RefreshTokens
            .Where(t => t.UserId == user.Id && t.RevokedAt == null)
            .ToListAsync();
        foreach (var t in active) t.RevokedAt = DateTime.UtcNow;

        await db.SaveChangesAsync();

        return Results.Ok(new { message = "Password has been reset." });
    }

    private static async Task<IResult> Refresh(
        RefreshRequest request, AppDbContext db, ITokenService tokens, HttpContext http)
    {
        var unauthorized = Results.Problem(
            statusCode: StatusCodes.Status401Unauthorized, title: "Invalid refresh token.");

        if (string.IsNullOrWhiteSpace(request.RefreshToken)) return unauthorized;

        var hash = TokenSecurity.Hash(request.RefreshToken.Trim());
        var stored = await db.RefreshTokens
            .Include(t => t.User)
            .FirstOrDefaultAsync(t => t.TokenHash == hash);

        if (stored is null) return unauthorized;

        if (stored.RevokedAt is not null)
        {
            var family = await db.RefreshTokens
                .Where(t => t.UserId == stored.UserId && t.RevokedAt == null)
                .ToListAsync();
            foreach (var t in family) t.RevokedAt = DateTime.UtcNow;
            await db.SaveChangesAsync();
            return unauthorized;
        }

        if (stored.ExpiresAt <= DateTime.UtcNow) return unauthorized;

        var user = stored.User;
        if (user.AccountStatus != AccountStatus.Active) return unauthorized;

        var newRaw = TokenSecurity.Generate();
        var newRefreshExpiry = DateTime.UtcNow.AddDays(RefreshDays);
        var replacement = new RefreshToken
        {
            UserId = user.Id,
            TokenHash = TokenSecurity.Hash(newRaw),
            ExpiresAt = newRefreshExpiry,
            CreatedByIp = http.Connection.RemoteIpAddress?.ToString()
        };

        stored.RevokedAt = DateTime.UtcNow;
        stored.ReplacedByToken = replacement;
        db.RefreshTokens.Add(replacement);
        await db.SaveChangesAsync();

        var (jwt, expiresAt) = tokens.CreateToken(user);
        return Results.Ok(new
        {
            token = jwt,
            expiresAt,
            refreshToken = newRaw,
            refreshTokenExpiresAt = newRefreshExpiry
        });
    }

    private static async Task<IResult> Logout(RefreshRequest request, ClaimsPrincipal principal, AppDbContext db)
    {
        if (principal.TryGetUserId(out var userId) && !string.IsNullOrWhiteSpace(request.RefreshToken))
        {
            var hash = TokenSecurity.Hash(request.RefreshToken.Trim());
            var stored = await db.RefreshTokens.FirstOrDefaultAsync(t => t.TokenHash == hash && t.UserId == userId);
            if (stored is not null && stored.RevokedAt is null)
            {
                stored.RevokedAt = DateTime.UtcNow;
                await db.SaveChangesAsync();
            }
        }

        return Results.Ok(new { message = "Logged out." });
    }
}
