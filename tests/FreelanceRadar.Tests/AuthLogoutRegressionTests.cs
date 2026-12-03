using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using FreelanceRadar.Services;
using Microsoft.EntityFrameworkCore;

namespace FreelanceRadar.Tests;

public sealed class AuthLogoutRegressionTests(RegressionApiFactory factory) : IClassFixture<RegressionApiFactory>
{
    [Fact]
    public async Task Logout_WithoutAccessToken_ReturnsUnauthorized()
    {
        var account = await factory.RegisterAndLoginAsync("alice");
        using var client = factory.CreateClient();

        var response = await client.PostAsJsonAsync("/api/auth/logout", new
        {
            refreshToken = account.RefreshToken
        });

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Logout_WithValidRefreshToken_ReturnsSuccessAndRevokesToken()
    {
        var account = await factory.RegisterAndLoginAsync("alice");
        using var client = factory.AuthenticatedClient(account.AccessToken!);

        var response = await client.PostAsJsonAsync("/api/auth/logout", new
        {
            refreshToken = account.RefreshToken
        });
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        var tokenHash = TokenSecurity.Hash(account.RefreshToken!);
        var revokedAt = await factory.WithDbAsync(db => db.RefreshTokens
            .Where(token => token.TokenHash == tokenHash)
            .Select(token => token.RevokedAt)
            .SingleAsync());

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("Logged out.", body.GetProperty("message").GetString());
        Assert.NotNull(revokedAt);
    }

    [Fact]
    public async Task Logout_WithUnknownRefreshToken_ReturnsSuccessWithoutRevokingStoredTokens()
    {
        var account = await factory.RegisterAndLoginAsync("alice");
        using var client = factory.AuthenticatedClient(account.AccessToken!);

        var response = await client.PostAsJsonAsync("/api/auth/logout", new
        {
            refreshToken = "unknown-refresh-token"
        });
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        var storedTokenRevokedAt = await factory.WithDbAsync(db => db.RefreshTokens
            .Where(token => token.UserId == account.Id)
            .Select(token => token.RevokedAt)
            .SingleAsync());

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("Logged out.", body.GetProperty("message").GetString());
        Assert.Null(storedTokenRevokedAt);
    }

    [Fact]
    public async Task Logout_WithAnotherUsersRefreshToken_ReturnsSuccessWithoutRevokingIt()
    {
        var caller = await factory.RegisterAndLoginAsync("alice");
        var otherUser = await factory.RegisterAndLoginAsync("bob");
        using var client = factory.AuthenticatedClient(caller.AccessToken!);

        var response = await client.PostAsJsonAsync("/api/auth/logout", new
        {
            refreshToken = otherUser.RefreshToken
        });
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        var tokenHash = TokenSecurity.Hash(otherUser.RefreshToken!);
        var storedToken = await factory.WithDbAsync(db => db.RefreshTokens
            .Where(token => token.TokenHash == tokenHash)
            .Select(token => new { token.UserId, token.RevokedAt })
            .SingleAsync());

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("Logged out.", body.GetProperty("message").GetString());
        Assert.Equal(otherUser.Id, storedToken.UserId);
        Assert.Null(storedToken.RevokedAt);
    }
}
