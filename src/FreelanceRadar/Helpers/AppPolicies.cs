namespace FreelanceRadar.Helpers;

public static class Policies
{
    public const string AdminOnly = "AdminOnly";
    public const string AuthenticatedUser = "AuthenticatedUser";
}

public static class AppPoliciesExtensions
{
    public static IServiceCollection AddAppPolicies(this IServiceCollection services)
    {
        services.AddAuthorizationBuilder()
            .AddPolicy(Policies.AdminOnly, policy => policy.RequireRole("Admin"))
            .AddPolicy(Policies.AuthenticatedUser, policy => policy.RequireAuthenticatedUser());

        return services;
    }
}