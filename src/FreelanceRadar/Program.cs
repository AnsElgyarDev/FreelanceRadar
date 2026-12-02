using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using FreelanceRadar.Data;
using FreelanceRadar.Endpoints;
using FreelanceRadar.Helpers;
using FreelanceRadar.Middlewares;
using FreelanceRadar.Models;
using FreelanceRadar.Services;
using FreelanceRadar.Services.Ai;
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

builder.Services.AddOptions<AiProviderOptions>()
    .Bind(builder.Configuration.GetSection(AiProviderOptions.SectionName))
    .Validate(options =>
        !options.Enabled ||
        (!string.IsNullOrWhiteSpace(options.Endpoint) &&
         Uri.TryCreate(options.Endpoint, UriKind.Absolute, out var endpoint) &&
         endpoint.Scheme == Uri.UriSchemeHttps &&
         !string.IsNullOrWhiteSpace(options.ApiKey) &&
         !string.IsNullOrWhiteSpace(options.Model)),
        "AiProvider settings require an HTTPS Endpoint, ApiKey, and Model when Enabled is true. Set secrets using user-secrets or environment variables.")
    .Validate(options => options.TimeoutSeconds is >= 1 and <= 300,
        "AiProvider:TimeoutSeconds must be between 1 and 300.")
    .Validate(options => options.MaxInputCharacters is >= 1 and <= 100_000,
        "AiProvider:MaxInputCharacters must be between 1 and 100000.")
    .Validate(options => options.MaxOutputCharacters is >= 1 and <= 100_000,
        "AiProvider:MaxOutputCharacters must be between 1 and 100000.")
    .Validate(options => options.MaxOutputTokens is >= 1 and <= 65_536,
        "AiProvider:MaxOutputTokens must be between 1 and 65536.")
    .Validate(options => options.MaxRetries is >= 0 and <= 5,
        "AiProvider:MaxRetries must be between 0 and 5.")
    .Validate(options => options.MaxRequestsPerMinute is >= 1 and <= 1_000,
        "AiProvider:MaxRequestsPerMinute must be between 1 and 1000.")
    .ValidateOnStart();
builder.Services.AddHttpClient<GeminiAiProvider>((services, client) =>
{
    var options = services.GetRequiredService<Microsoft.Extensions.Options.IOptions<AiProviderOptions>>().Value;
    client.Timeout = TimeSpan.FromSeconds(options.TimeoutSeconds);
});
builder.Services.AddSingleton<IAiProvider>(services =>
{
    var options = services.GetRequiredService<Microsoft.Extensions.Options.IOptions<AiProviderOptions>>().Value;
    return options.Enabled
        ? services.GetRequiredService<GeminiAiProvider>()
        : new UnavailableAiProvider(services.GetRequiredService<Microsoft.Extensions.Options.IOptions<AiProviderOptions>>());
});
builder.Services.AddScoped<IProfessionalContextService, ProfessionalContextService>();
builder.Services.AddScoped<IOpportunityIntelligenceService, OpportunityIntelligenceService>();
builder.Services.AddScoped<IPrioritizationService, PrioritizationService>();
builder.Services.AddScoped<IProposalService, ProposalService>();
builder.Services.AddScoped<IAssistantService, AssistantService>();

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
api.MapIntelligenceEndpoints();
api.MapPrioritizationEndpoints();
api.MapProposalEndpoints();
api.MapAssistantEndpoints();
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