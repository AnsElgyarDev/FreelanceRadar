using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using FreelanceRadar.Data;
using FreelanceRadar.Endpoints;
using FreelanceRadar.Helpers;
using FreelanceRadar.Middlewares;
using FreelanceRadar.Models;
using FreelanceRadar.Services;
using Scalar.AspNetCore;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection")));
builder.Services.AddOpenApi();
builder.Services.AddProblemDetails();
builder.Services.AddMemoryCache();
builder.Services.AddCors(o => o.AddPolicy("Frontend", p => p
    .WithOrigins("http://localhost:3000")
    .AllowAnyHeader()
    .AllowAnyMethod()));
builder.Services.AddExceptionHandler<GlobalExceptionHandler>();
builder.Services.AddSingleton<IEmailSender, LoggingEmailSender>();

builder.Services.AddAppPolicies();
builder.Services.AddJwtAuth();

builder.Services.AddOptions<EncryptionSettings>()
    .Bind(builder.Configuration.GetSection(EncryptionSettings.SectionName))
    .Validate(s => s.IsKeyValid(),
        "EncryptionSettings:Key must be Base64 of exactly 32 bytes. Set it using user-secrets or an environment variable.")
    .ValidateOnStart();
builder.Services.AddSingleton<IEncryptionService, EncryptionService>();

builder.Services.AddSingleton<IPasswordHasher<User>, PasswordHasher<User>>();
builder.Services.AddScoped<ITokenService, TokenService>();

var app = builder.Build();

app.UseMiddleware<RequestLogMiddleware>();
app.UseExceptionHandler();
app.UseHttpsRedirection();

app.UseCors("Frontend");

app.UseAuthentication();
app.UseAuthorization();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
    app.MapScalarApiReference();
    app.MapGet("/", () => Results.Redirect("/scalar/v1")).ExcludeFromDescription();

    // Swagger For Kharashy 
    // app.UseSwaggerUI(options =>
    // {
    //     options.SwaggerEndpoint("/openapi/v1.json", "v1");
    // });

    // app.MapGet("/", () => Results.Redirect("/swagger")).ExcludeFromDescription();
}

var api = app.MapGroup("/api");
api.MapCatalogEndpoints();
api.MapPlatformEndpoints();
api.MapOpportunityEndpoints();
api.MapSavedOpportunityEndpoints();
api.MapApplicationEndpoints();
api.MapUserPreferenceEndpoints();
api.MapMatchingEndpoints();
api.MapDashboardEndpoints();
api.MapProfileEndpoints();
api.MapExperienceEndpoints();
api.MapPortfolioEndpoints();
app.MapEducationEndpoints();
app.MapCertificationEndpoints();
app.MapLanguageEndpoints();
app.MapTrackEndpoints();
app.MapCvEndpoints();
app.MapGet("/health", () => Results.Ok(new { status = "healthy" }));
app.MapAuthEndpoints();
app.MapUserEndpoints();

app.Run();