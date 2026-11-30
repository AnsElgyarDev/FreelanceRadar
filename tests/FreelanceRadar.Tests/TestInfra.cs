using System.Net.Http.Json;
using System.Security.Claims;
using System.Text.Encodings.Web;
using System.Text.Json;
using FreelanceRadar.Data;
using FreelanceRadar.Models;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace FreelanceRadar.Tests;

// Needs `public partial class Program { }` at the end of Program.cs
public sealed class ApiFactory : WebApplicationFactory<Program>
{
    // Each factory gets its own throw-away database on LocalDB.
    // Override with env var TEST_DB_CONNECTION (e.g. a full SQL Server connection string, without Database=).
    private readonly string _dbName = $"FreelanceRadar_Tests_{Guid.NewGuid():N}";

    private string ConnectionString
    {
        get
        {
            var baseCs = Environment.GetEnvironmentVariable("TEST_DB_CONNECTION")
                         ?? @"Server=(localdb)\MSSQLLocalDB;Trusted_Connection=True;TrustServerCertificate=True";
            return $"{baseCs.TrimEnd(';')};Database={_dbName}";
        }
    }

    public ApiFactory()
    {
        // Program.cs reads these while the builder is created, so environment variables are the safest way.
        Environment.SetEnvironmentVariable("Jwt__Key", "test-jwt-key-test-jwt-key-test-jwt-key-1234");
        Environment.SetEnvironmentVariable("Jwt__Issuer", "TestIssuer");
        Environment.SetEnvironmentVariable("Jwt__Audience", "TestAudience");
        Environment.SetEnvironmentVariable("EncryptionSettings__Key", Convert.ToBase64String(new byte[32]));
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");
        builder.ConfigureServices(services =>
        {
            // remove every registration tied to AppDbContext (version-independent)
            foreach (var d in services
                         .Where(d => d.ServiceType.IsGenericType &&
                                     d.ServiceType.GenericTypeArguments.Contains(typeof(AppDbContext)))
                         .ToList())
                services.Remove(d);

            services.AddDbContext<AppDbContext>(o => o.UseSqlServer(ConnectionString));

            // Requests with the X-Test-UserId header use the fake test auth;
            // everything else (e.g. real login tokens in AuthFlowTests) goes to the real JWT scheme.
            services.AddAuthentication(o =>
                {
                    o.DefaultScheme = "TestOrReal";
                    o.DefaultAuthenticateScheme = "TestOrReal";
                    o.DefaultChallengeScheme = "TestOrReal";
                })
                .AddPolicyScheme("TestOrReal", null, o =>
                {
                    o.ForwardDefaultSelector = ctx =>
                        ctx.Request.Headers.ContainsKey(TestAuthHandler.Header)
                            ? TestAuthHandler.Scheme
                            : "Bearer"; // JwtBearerDefaults.AuthenticationScheme
                })
                .AddScheme<AuthenticationSchemeOptions, TestAuthHandler>(TestAuthHandler.Scheme, _ => { });
        });
    }

    protected override IHost CreateHost(IHostBuilder builder)
    {
        var host = base.CreateHost(builder);
        using var scope = host.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        db.Database.Migrate(); // real schema from your migrations
        InactiveSkillId = Seed(db);
        return host;
    }

    public int InactiveSkillId { get; private set; }

    // Tests expect: categories 1..3, skills 1..3 active, skill 4 inactive.
    // On a fresh database the identity column generates exactly these ids in insertion order.
    // If your migrations already seed (HasData) categories/skills, remove this and align the ids in the tests.
    private static int Seed(AppDbContext db)
    {
        if (!db.Categories.Any())
        {
            db.Categories.AddRange(
                new Category { Name = "Web Development", Slug = "web-development" },
                new Category { Name = "Mobile Development", Slug = "mobile-development" },
                new Category { Name = "Backend / API", Slug = "backend-api" });
            db.SaveChanges();
        }

        if (!db.Skills.Any())
        {
            db.Skills.AddRange(
                new Skill { Name = "C#", NormalizedName = "C#", IsActive = true },
                new Skill { Name = "React", NormalizedName = "REACT", IsActive = true },
                new Skill { Name = "Flutter", NormalizedName = "FLUTTER", IsActive = true },
                new Skill { Name = "Legacy Skill", NormalizedName = "LEGACY SKILL", IsActive = false });
            db.SaveChanges();
        }

        // Always make sure at least one inactive skill exists and expose its real id to the tests.
        var inactive = db.Skills.FirstOrDefault(s => !s.IsActive);
        if (inactive is null)
        {
            inactive = new Skill { Name = "Inactive Test Skill", NormalizedName = "INACTIVE TEST SKILL", IsActive = false };
            db.Skills.Add(inactive);
            db.SaveChanges();
        }
        return inactive.Id;
    }

    public HttpClient ClientFor(Guid? userId = null)
    {
        var c = CreateClient();
        if (userId is { } id) c.DefaultRequestHeaders.Add(TestAuthHandler.Header, id.ToString());
        return c;
    }

    public async Task<Guid> CreateUserAsync(bool active = true)
    {
        using var scope = Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var id = Guid.NewGuid();
        db.Users.Add(new User
        {
            Id = id,
            Email = $"{id:N}@test.com",
            PasswordHash = "x",
            AccountStatus = active ? AccountStatus.Active : AccountStatus.Suspended
        });
        await db.SaveChangesAsync();
        return id;
    }

    public async Task<HttpClient> NewUserClientAsync() => ClientFor(await CreateUserAsync());

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            // Don't use Services here: by now the host is already disposed.
            // Open a fresh context on the same connection string just to drop the test database.
            try
            {
                var options = new DbContextOptionsBuilder<AppDbContext>().UseSqlServer(ConnectionString).Options;
                using var db = new AppDbContext(options);
                db.Database.EnsureDeleted();
            }
            catch
            {
                // best effort: a leftover FreelanceRadar_Tests_* database is harmless
            }
        }
        base.Dispose(disposing);
    }
}

public sealed class TestAuthHandler(
    IOptionsMonitor<AuthenticationSchemeOptions> options, ILoggerFactory logger, UrlEncoder encoder)
    : AuthenticationHandler<AuthenticationSchemeOptions>(options, logger, encoder)
{
    public new const string Scheme = "Test";
    public const string Header = "X-Test-UserId";

    protected override Task<AuthenticateResult> HandleAuthenticateAsync()
    {
        if (!Request.Headers.TryGetValue(Header, out var value))
            return Task.FromResult(AuthenticateResult.NoResult());

        var id = value.ToString();
        var identity = new ClaimsIdentity(
            [new Claim(ClaimTypes.NameIdentifier, id), new Claim("sub", id)], Scheme);
        var ticket = new AuthenticationTicket(new ClaimsPrincipal(identity), Scheme);
        return Task.FromResult(AuthenticateResult.Success(ticket));
    }
}

public static class TestExtensions
{
    public static async Task<JsonElement> Json(this HttpResponseMessage r) =>
        await r.Content.ReadFromJsonAsync<JsonElement>();

    public static bool HasErrorOn(this JsonElement body, string key) =>
        body.TryGetProperty("errors", out var e) && e.TryGetProperty(key, out _);
}

public static class TestData
{
    public static Dictionary<string, object?> Profile(params (string Key, object? Value)[] overrides)
    {
        var d = new Dictionary<string, object?>
        {
            ["fullName"] = "Ahmed Mahmoud",
            ["headline"] = "Senior .NET Backend Developer",
            ["country"] = "Egypt",
            ["yearsOfExperience"] = 5,
            ["experienceLevel"] = "Senior"
        };
        foreach (var (k, v) in overrides) d[k] = v;
        return d;
    }
}
