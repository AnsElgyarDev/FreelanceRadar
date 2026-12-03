using System.Collections.Concurrent;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.RegularExpressions;
using FreelanceRadar.Data;
using FreelanceRadar.Models;
using FreelanceRadar.Services;
using FreelanceRadar.Services.Ai;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Hosting;

namespace FreelanceRadar.Tests;

public sealed class RegressionApiFactory : WebApplicationFactory<Program>
{
    private const string TestPassword = "TestPass!123";
    private readonly string _databaseName = $"FreelanceRadar_Regression_{Guid.NewGuid():N}";

    private string ConnectionString
    {
        get
        {
            var baseConnection = Environment.GetEnvironmentVariable("TEST_DB_CONNECTION")
                                 ?? @"Server=(localdb)\MSSQLLocalDB;Trusted_Connection=True;TrustServerCertificate=True";
            return $"{baseConnection.TrimEnd(';')};Database={_databaseName}";
        }
    }

    public RecordingEmailSender EmailSender { get; } = new();
    public FakeAiProvider AiProvider { get; } = new();

    public RegressionApiFactory()
    {
        Environment.SetEnvironmentVariable("Jwt__Key", "test-jwt-key-test-jwt-key-test-jwt-key-1234");
        Environment.SetEnvironmentVariable("Jwt__Issuer", "TestIssuer");
        Environment.SetEnvironmentVariable("Jwt__Audience", "TestAudience");
        Environment.SetEnvironmentVariable("EncryptionSettings__Key", Convert.ToBase64String(new byte[32]));
        Environment.SetEnvironmentVariable("AiProvider__Enabled", "false");
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");
        builder.ConfigureServices(services =>
        {
            foreach (var descriptor in services
                         .Where(d => d.ServiceType.IsGenericType &&
                                     d.ServiceType.GenericTypeArguments.Contains(typeof(AppDbContext)))
                         .ToList())
            {
                services.Remove(descriptor);
            }

            services.AddDbContext<AppDbContext>(options => options.UseSqlServer(ConnectionString));
            services.RemoveAll<IEmailSender>();
            services.AddSingleton(EmailSender);
            services.AddSingleton<IEmailSender>(EmailSender);
            services.RemoveAll<IAiProvider>();
            services.AddSingleton<IAiProvider>(AiProvider);
        });
    }

    protected override IHost CreateHost(IHostBuilder builder)
    {
        var host = base.CreateHost(builder);
        using var scope = host.Services.CreateScope();
        scope.ServiceProvider.GetRequiredService<AppDbContext>().Database.Migrate();
        return host;
    }

    public async Task<TestAccount> RegisterAndLoginAsync(string name)
    {
        var email = $"{name}-{Guid.NewGuid():N}@example.test";
        using var client = CreateClient();
        var register = await client.PostAsJsonAsync("/api/auth/register", new
        {
            fullName = name == "alice" ? "Alice Regression" : "Bob Regression",
            email,
            password = TestPassword,
            country = "Egypt"
        });
        register.EnsureSuccessStatusCode();
        var registration = await register.Content.ReadFromJsonAsync<RegistrationResponse>();
        if (registration is null)
            throw new InvalidOperationException("Registration returned no response body.");

        var login = await LoginAsync(email, TestPassword);
        return new TestAccount(email, TestPassword, registration.Id, login.Token, login.RefreshToken);
    }

    public async Task<LoginResponse> LoginAsync(string email, string password)
    {
        using var client = CreateClient();
        var response = await client.PostAsJsonAsync("/api/auth/login", new { email, password });
        response.EnsureSuccessStatusCode();
        var login = await response.Content.ReadFromJsonAsync<LoginResponse>();
        return login ?? throw new InvalidOperationException("Login returned no response body.");
    }

    public async Task<TestAccount> CreateDatabaseUserAsync(
        string name,
        string role = "User",
        AccountStatus status = AccountStatus.Active)
    {
        var email = $"{name}-{Guid.NewGuid():N}@example.test";
        using var scope = Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var hasher = scope.ServiceProvider.GetRequiredService<Microsoft.AspNetCore.Identity.IPasswordHasher<User>>();
        var user = new User
        {
            Email = email,
            Role = role,
            AccountStatus = status
        };
        user.PasswordHash = hasher.HashPassword(user, TestPassword);
        db.Users.Add(user);
        await db.SaveChangesAsync();

        return new TestAccount(email, TestPassword, user.Id, null, null);
    }

    public async Task<string> AddExpiredVerificationTokenAsync(Guid userId)
    {
        var rawToken = TokenSecurity.Generate();
        using var scope = Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        db.EmailVerificationTokens.Add(new EmailVerificationToken
        {
            UserId = userId,
            TokenHash = TokenSecurity.Hash(rawToken),
            ExpiresAt = DateTime.UtcNow.AddHours(-1)
        });
        await db.SaveChangesAsync();
        return rawToken;
    }

    public async Task<string> AddExpiredPasswordResetTokenAsync(Guid userId)
    {
        var rawToken = TokenSecurity.Generate();
        using var scope = Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        db.PasswordResetTokens.Add(new PasswordResetToken
        {
            UserId = userId,
            TokenHash = TokenSecurity.Hash(rawToken),
            ExpiresAt = DateTime.UtcNow.AddHours(-1)
        });
        await db.SaveChangesAsync();
        return rawToken;
    }

    public async Task ExpireRefreshTokenAsync(string rawToken)
    {
        using var scope = Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var hash = TokenSecurity.Hash(rawToken);
        var token = await db.RefreshTokens.SingleAsync(t => t.TokenHash == hash);
        token.ExpiresAt = DateTime.UtcNow.AddMinutes(-1);
        await db.SaveChangesAsync();
    }

    public async Task<TResult> WithDbAsync<TResult>(Func<AppDbContext, Task<TResult>> action)
    {
        using var scope = Services.CreateScope();
        return await action(scope.ServiceProvider.GetRequiredService<AppDbContext>());
    }

    public async Task WithDbAsync(Func<AppDbContext, Task> action)
    {
        using var scope = Services.CreateScope();
        await action(scope.ServiceProvider.GetRequiredService<AppDbContext>());
    }

    public HttpClient AuthenticatedClient(string token)
    {
        var client = CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return client;
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            try
            {
                var options = new DbContextOptionsBuilder<AppDbContext>()
                    .UseSqlServer(ConnectionString)
                    .Options;
                using var db = new AppDbContext(options);
                db.Database.EnsureDeleted();
            }
            catch
            {
            }
        }

        base.Dispose(disposing);
    }

    public static string TokenFromEmail(OutboundEmail email)
    {
        var match = Regex.Match(email.Body, @"[?&]token=([A-Za-z0-9_-]+)");
        return match.Success
            ? Uri.UnescapeDataString(match.Groups[1].Value)
            : throw new InvalidOperationException("The captured email did not contain a token link.");
    }

    public const string Password = TestPassword;
}

public sealed record TestAccount(
    string Email,
    string Password,
    Guid Id,
    string? AccessToken,
    string? RefreshToken);

public sealed record RegistrationResponse(Guid Id, string Email, string FullName, bool IsEmailVerified);

public sealed record LoginResponse(
    string Token,
    DateTime ExpiresAt,
    string RefreshToken,
    DateTime RefreshTokenExpiresAt);

public sealed record OutboundEmail(string To, string Subject, string Body);

public sealed class RecordingEmailSender : IEmailSender
{
    private readonly ConcurrentQueue<OutboundEmail> _emails = new();

    public Task SendAsync(string to, string subject, string body)
    {
        _emails.Enqueue(new OutboundEmail(to, subject, body));
        return Task.CompletedTask;
    }

    public OutboundEmail Latest(string to, string subject) =>
        _emails
            .Where(email => email.To == to && email.Subject == subject)
            .LastOrDefault()
        ?? throw new InvalidOperationException($"No captured {subject} email was sent to {to}.");

    public bool HasEmail(string to, string subject) =>
        _emails.Any(email => email.To == to && email.Subject == subject);
}

public sealed class FakeAiProvider : IAiProvider
{
    private readonly ConcurrentQueue<AiProviderResult> _results = new();
    private readonly ConcurrentQueue<AiProviderRequest> _requests = new();

    public IReadOnlyCollection<AiProviderRequest> Requests => _requests.ToArray();

    public void Enqueue(AiProviderResult result) => _results.Enqueue(result);

    public void Clear()
    {
        while (_results.TryDequeue(out _)) { }
        while (_requests.TryDequeue(out _)) { }
    }

    public Task<AiProviderResult> GenerateAsync(AiProviderRequest request, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        _requests.Enqueue(request);
        return Task.FromResult(_results.TryDequeue(out var result)
            ? result
            : AiProviderResult.Success("Deterministic fake provider response."));
    }
}
