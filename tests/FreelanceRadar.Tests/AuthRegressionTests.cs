using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using FreelanceRadar.Models;
using Microsoft.EntityFrameworkCore;

namespace FreelanceRadar.Tests;

public sealed class AuthRegressionTests(RegressionApiFactory factory) : IClassFixture<RegressionApiFactory>
{
    [Fact]
    public async Task Register_ResponseContainsNoPasswordHashOrToken()
    {
        using var client = factory.CreateClient();
        var response = await client.PostAsJsonAsync("/api/auth/register", new
        {
            fullName = "Alice Regression",
            email = $"alice-{Guid.NewGuid():N}@example.test",
            password = RegressionApiFactory.Password,
            country = "Egypt"
        });

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.True(body.GetProperty("id").GetGuid() != Guid.Empty);
        Assert.True(body.GetProperty("email").GetString()!.EndsWith("@example.test", StringComparison.Ordinal));
        Assert.Equal("Alice Regression", body.GetProperty("fullName").GetString());
        Assert.False(body.GetProperty("isEmailVerified").GetBoolean());
        Assert.False(body.TryGetProperty("passwordHash", out _));
        Assert.False(body.TryGetProperty("token", out _));
        Assert.False(body.TryGetProperty("refreshToken", out _));
    }

    [Fact]
    public async Task RegisterLoginAndCurrentUser_ReturnPublicDataForEachOwner()
    {
        var alice = await factory.RegisterAndLoginAsync("alice");
        var bob = await factory.RegisterAndLoginAsync("bob");
        Assert.False(string.IsNullOrWhiteSpace(alice.AccessToken));
        Assert.False(string.IsNullOrWhiteSpace(alice.RefreshToken));
        Assert.False(string.IsNullOrWhiteSpace(bob.AccessToken));
        Assert.False(string.IsNullOrWhiteSpace(bob.RefreshToken));

        using var aliceClient = factory.AuthenticatedClient(alice.AccessToken!);
        using var bobClient = factory.AuthenticatedClient(bob.AccessToken!);
        var aliceResponse = await aliceClient.GetAsync("/api/users/me");
        var bobResponse = await bobClient.GetAsync("/api/users/me");

        Assert.Equal(HttpStatusCode.OK, aliceResponse.StatusCode);
        Assert.Equal(HttpStatusCode.OK, bobResponse.StatusCode);
        var aliceBody = await aliceResponse.Content.ReadFromJsonAsync<JsonElement>();
        var bobBody = await bobResponse.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(alice.Id, aliceBody.GetProperty("id").GetGuid());
        Assert.Equal(alice.Email, aliceBody.GetProperty("email").GetString());
        Assert.Equal(bob.Id, bobBody.GetProperty("id").GetGuid());
        Assert.NotEqual(aliceBody.GetProperty("id").GetGuid(), bobBody.GetProperty("id").GetGuid());
        Assert.False(aliceBody.TryGetProperty("passwordHash", out _));
        Assert.False(aliceBody.TryGetProperty("token", out _));
        Assert.False(aliceBody.TryGetProperty("refreshToken", out _));
    }

    [Theory]
    [InlineData("fullName", "", "valid.person@example.test", "TestPass!123")]
    [InlineData("fullName", "A", "valid.person@example.test", "TestPass!123")]
    [InlineData("email", "Valid Person", "not-an-email", "TestPass!123")]
    [InlineData("password", "Valid Person", "valid.person@example.test", "weak")]
    [InlineData("password", "Valid Person", "alice@example.test", "AlicePass!123")]
    public async Task Register_InvalidFields_ReturnFieldValidation(
        string invalidField,
        string fullName,
        string email,
        string password)
    {
        using var client = factory.CreateClient();
        var response = await client.PostAsJsonAsync("/api/auth/register", new
        {
            fullName,
            email,
            password,
            country = "Egypt"
        });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.True(body.GetProperty("errors").TryGetProperty(invalidField, out _));
    }

    [Fact]
    public async Task Register_OverlongFields_ReturnFieldValidation()
    {
        using var client = factory.CreateClient();
        var response = await client.PostAsJsonAsync("/api/auth/register", new
        {
            fullName = new string('A', 101),
            email = $"{new string('a', 243)}@example.test",
            password = $"A1!{new string('a', 126)}",
            country = "Egypt"
        });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var errors = (await response.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("errors");
        Assert.True(errors.TryGetProperty("fullName", out _));
        Assert.True(errors.TryGetProperty("email", out _));
        Assert.True(errors.TryGetProperty("password", out _));
    }

    [Fact]
    public async Task Register_DuplicateEmail_ReturnsConflict()
    {
        var account = await factory.RegisterAndLoginAsync("alice");
        using var client = factory.CreateClient();
        var response = await client.PostAsJsonAsync("/api/auth/register", new
        {
            fullName = "Duplicate Alice",
            email = account.Email,
            password = account.Password,
            country = "Egypt"
        });

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("Email is already registered.", body.GetProperty("title").GetString());
        Assert.False(body.TryGetProperty("passwordHash", out _));
    }

    [Theory]
    [InlineData("missing.user@example.test", "TestPass!123")]
    [InlineData("registered.user", "WrongPass!123")]
    public async Task Login_InvalidCredentials_ReturnsUnauthorized(string emailMode, string password)
    {
        var account = emailMode == "registered.user"
            ? await factory.RegisterAndLoginAsync("alice")
            : null;
        var email = account?.Email ?? emailMode;
        using var client = factory.CreateClient();
        var response = await client.PostAsJsonAsync("/api/auth/login", new { email, password });

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("Invalid email or password.", body.GetProperty("title").GetString());
        Assert.False(body.TryGetProperty("token", out _));
        Assert.False(body.TryGetProperty("refreshToken", out _));
    }

    [Fact]
    public async Task Login_SuspendedAccount_ReturnsForbidden()
    {
        var account = await factory.CreateDatabaseUserAsync("suspended", status: AccountStatus.Suspended);
        using var client = factory.CreateClient();
        var response = await client.PostAsJsonAsync("/api/auth/login", new
        {
            email = account.Email,
            password = account.Password
        });

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("Account is not active.", body.GetProperty("title").GetString());
    }

    [Fact]
    public async Task VerifyEmail_CapturedTokenVerifiesOnce_AndReplayIsRejected()
    {
        var account = await factory.RegisterAndLoginAsync("alice");
        var email = factory.EmailSender.Latest(account.Email, "Verify your email");
        var token = RegressionApiFactory.TokenFromEmail(email);
        using var client = factory.CreateClient();

        var verify = await client.PostAsJsonAsync("/api/auth/verify-email", new { token });
        var replay = await client.PostAsJsonAsync("/api/auth/verify-email", new { token });

        Assert.Equal(HttpStatusCode.OK, verify.StatusCode);
        Assert.Equal("Email verified.", (await verify.Content.ReadFromJsonAsync<JsonElement>())
            .GetProperty("message").GetString());
        Assert.Equal(HttpStatusCode.BadRequest, replay.StatusCode);
        var verified = await factory.WithDbAsync(db => db.Users
            .Where(user => user.Id == account.Id)
            .Select(user => user.IsEmailVerified)
            .SingleAsync());
        var storedHash = await factory.WithDbAsync(db => db.EmailVerificationTokens
            .Where(item => item.UserId == account.Id)
            .Select(item => item.TokenHash)
            .SingleAsync());
        Assert.True(verified);
        Assert.Equal(FreelanceRadar.Services.TokenSecurity.Hash(token), storedHash);
        Assert.NotEqual(token, storedHash);
    }

    [Theory]
    [InlineData("unknown")]
    [InlineData("expired")]
    [InlineData("malformed")]
    public async Task VerifyEmail_UnknownExpiredOrMalformedToken_ReturnsBadRequest(string tokenKind)
    {
        var account = await factory.RegisterAndLoginAsync("alice");
        var token = tokenKind switch
        {
            "expired" => await factory.AddExpiredVerificationTokenAsync(account.Id),
            "malformed" => "not-a-valid-token",
            _ => "unknown-token"
        };
        using var client = factory.CreateClient();

        var response = await client.PostAsJsonAsync("/api/auth/verify-email", new { token });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("Invalid or expired token.", body.GetProperty("title").GetString());
    }

    [Fact]
    public async Task ResendVerification_UsesSameMessageForUnknownEmail_AndInvalidatesPreviousLink()
    {
        var account = await factory.RegisterAndLoginAsync("alice");
        var originalToken = RegressionApiFactory.TokenFromEmail(
            factory.EmailSender.Latest(account.Email, "Verify your email"));
        using var client = factory.CreateClient();

        var known = await client.PostAsJsonAsync("/api/auth/resend-verification", new { email = account.Email });
        var unknownEmail = $"missing-{Guid.NewGuid():N}@example.test";
        var unknown = await client.PostAsJsonAsync("/api/auth/resend-verification", new { email = unknownEmail });
        var knownBody = await known.Content.ReadFromJsonAsync<JsonElement>();
        var unknownBody = await unknown.Content.ReadFromJsonAsync<JsonElement>();
        var replacementToken = RegressionApiFactory.TokenFromEmail(
            factory.EmailSender.Latest(account.Email, "Verify your email"));
        var oldTokenResponse = await client.PostAsJsonAsync("/api/auth/verify-email", new { token = originalToken });
        var replacementResponse = await client.PostAsJsonAsync("/api/auth/verify-email", new { token = replacementToken });

        Assert.Equal(HttpStatusCode.OK, known.StatusCode);
        Assert.Equal(HttpStatusCode.OK, unknown.StatusCode);
        Assert.Equal(knownBody.GetProperty("message").GetString(), unknownBody.GetProperty("message").GetString());
        Assert.Equal("If the account exists and is not verified, an email was sent.", knownBody.GetProperty("message").GetString());
        Assert.False(factory.EmailSender.HasEmail(unknownEmail, "Verify your email"));
        Assert.NotEqual(originalToken, replacementToken);
        Assert.Equal(HttpStatusCode.BadRequest, oldTokenResponse.StatusCode);
        Assert.Equal(HttpStatusCode.OK, replacementResponse.StatusCode);
    }

    [Fact]
    public async Task ForgotPassword_EnumeratesNoAccounts_ResetChangesPasswordAndRevokesRefreshTokens()
    {
        var account = await factory.RegisterAndLoginAsync("alice");
        var secondLogin = await factory.LoginAsync(account.Email, account.Password);
        using var client = factory.CreateClient();
        var known = await client.PostAsJsonAsync("/api/auth/forgot-password", new { email = account.Email });
        var unknownEmail = $"missing-{Guid.NewGuid():N}@example.test";
        var unknown = await client.PostAsJsonAsync("/api/auth/forgot-password", new { email = unknownEmail });
        var firstResetToken = RegressionApiFactory.TokenFromEmail(
            factory.EmailSender.Latest(account.Email, "Reset your password"));
        var secondKnown = await client.PostAsJsonAsync("/api/auth/forgot-password", new { email = account.Email });
        var knownBody = await known.Content.ReadFromJsonAsync<JsonElement>();
        var unknownBody = await unknown.Content.ReadFromJsonAsync<JsonElement>();
        var secondKnownBody = await secondKnown.Content.ReadFromJsonAsync<JsonElement>();
        var resetToken = RegressionApiFactory.TokenFromEmail(
            factory.EmailSender.Latest(account.Email, "Reset your password"));
        var invalidatedReset = await client.PostAsJsonAsync("/api/auth/reset-password", new
        {
            token = firstResetToken,
            newPassword = "OtherPass!789"
        });
        var reset = await client.PostAsJsonAsync("/api/auth/reset-password", new
        {
            token = resetToken,
            newPassword = "NewPass!456"
        });
        var replay = await client.PostAsJsonAsync("/api/auth/reset-password", new
        {
            token = resetToken,
            newPassword = "NewPass!456"
        });
        var oldPasswordLogin = await client.PostAsJsonAsync("/api/auth/login", new
        {
            email = account.Email,
            password = account.Password
        });
        var newPasswordLogin = await client.PostAsJsonAsync("/api/auth/login", new
        {
            email = account.Email,
            password = "NewPass!456"
        });
        var oldRefreshTokenHashes = new[]
        {
            FreelanceRadar.Services.TokenSecurity.Hash(account.RefreshToken!),
            FreelanceRadar.Services.TokenSecurity.Hash(secondLogin.RefreshToken)
        };
        var revokedOldRefreshTokens = await factory.WithDbAsync(db => db.RefreshTokens
            .Where(token => token.UserId == account.Id &&
                            oldRefreshTokenHashes.Contains(token.TokenHash) &&
                            token.RevokedAt != null)
            .CountAsync());

        Assert.Equal(HttpStatusCode.OK, known.StatusCode);
        Assert.Equal(HttpStatusCode.OK, unknown.StatusCode);
        Assert.Equal(HttpStatusCode.OK, secondKnown.StatusCode);
        Assert.Equal(knownBody.GetProperty("message").GetString(), unknownBody.GetProperty("message").GetString());
        Assert.Equal(knownBody.GetProperty("message").GetString(), secondKnownBody.GetProperty("message").GetString());
        Assert.Equal("If the account exists, a reset email was sent.", knownBody.GetProperty("message").GetString());
        Assert.False(factory.EmailSender.HasEmail(unknownEmail, "Reset your password"));
        Assert.NotEqual(firstResetToken, resetToken);
        Assert.Equal(HttpStatusCode.BadRequest, invalidatedReset.StatusCode);
        Assert.Equal(HttpStatusCode.OK, reset.StatusCode);
        Assert.Equal("Password has been reset.", (await reset.Content.ReadFromJsonAsync<JsonElement>())
            .GetProperty("message").GetString());
        Assert.Equal(HttpStatusCode.BadRequest, replay.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, oldPasswordLogin.StatusCode);
        Assert.Equal(HttpStatusCode.OK, newPasswordLogin.StatusCode);
        Assert.Equal(2, revokedOldRefreshTokens);
        Assert.NotEqual(secondLogin.RefreshToken, account.RefreshToken);
    }

    [Theory]
    [InlineData("unknown-token", "StrongPass!456")]
    [InlineData("weak-password", "weak")]
    [InlineData("missing-token", "StrongPass!456")]
    [InlineData("blank-token", "StrongPass!456")]
    [InlineData("expired-token", "StrongPass!456")]
    [InlineData("email-password", "email-localpart")]
    public async Task ResetPassword_InvalidOrExpiredTokenOrWeakPassword_ReturnsBadRequest(
        string tokenKind,
        string newPassword)
    {
        var account = await factory.RegisterAndLoginAsync("alice");
        using var client = factory.CreateClient();
        var token = tokenKind switch
        {
            "expired-token" => await factory.AddExpiredPasswordResetTokenAsync(account.Id),
            "email-password" => await GetPasswordResetTokenAsync(client, account.Email),
            "blank-token" => "",
            "missing-token" => null,
            _ => "unknown-reset-token"
        };
        if (tokenKind == "email-password")
            newPassword = $"{account.Email.Split('@')[0]}!A1";

        var response = await client.PostAsJsonAsync("/api/auth/reset-password", new
        {
            token,
            newPassword
        });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        if (tokenKind is "missing-token" or "blank-token")
            Assert.True(body.GetProperty("errors").TryGetProperty("token", out _));
        else if (tokenKind is "weak-password" or "email-password")
            Assert.True(body.GetProperty("errors").TryGetProperty("newPassword", out _));
        else
            Assert.Equal("Invalid or expired token.", body.GetProperty("title").GetString());
    }

    private async Task<string> GetPasswordResetTokenAsync(HttpClient client, string email)
    {
        var response = await client.PostAsJsonAsync("/api/auth/forgot-password", new { email });
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return RegressionApiFactory.TokenFromEmail(factory.EmailSender.Latest(email, "Reset your password"));
    }

    [Fact]
    public async Task Refresh_RotatesTokenAndReuseRevokesReplacement()
    {
        var account = await factory.RegisterAndLoginAsync("alice");
        using var client = factory.CreateClient();

        var rotated = await client.PostAsJsonAsync("/api/auth/refresh", new { refreshToken = account.RefreshToken });
        Assert.Equal(HttpStatusCode.OK, rotated.StatusCode);
        var rotatedBody = await rotated.Content.ReadFromJsonAsync<JsonElement>();
        var nextRefreshToken = rotatedBody.GetProperty("refreshToken").GetString();
        Assert.False(string.IsNullOrWhiteSpace(nextRefreshToken));
        Assert.NotEqual(account.RefreshToken, nextRefreshToken);
        Assert.False(string.IsNullOrWhiteSpace(rotatedBody.GetProperty("token").GetString()));
        Assert.True(rotatedBody.TryGetProperty("expiresAt", out _));
        Assert.True(rotatedBody.TryGetProperty("refreshTokenExpiresAt", out _));

        var reuse = await client.PostAsJsonAsync("/api/auth/refresh", new { refreshToken = account.RefreshToken });
        var replacementAfterFamilyRevocation = await client.PostAsJsonAsync("/api/auth/refresh", new
        {
            refreshToken = nextRefreshToken
        });
        Assert.Equal(HttpStatusCode.Unauthorized, reuse.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, replacementAfterFamilyRevocation.StatusCode);
    }

    [Theory]
    [InlineData("unknown")]
    [InlineData("expired")]
    [InlineData("blank")]
    public async Task Refresh_UnknownExpiredOrBlankToken_ReturnsUnauthorized(string tokenKind)
    {
        var account = await factory.RegisterAndLoginAsync("alice");
        var token = tokenKind switch
        {
            "expired" => account.RefreshToken!,
            "blank" => "",
            _ => "unknown-refresh-token"
        };
        if (tokenKind == "expired")
            await factory.ExpireRefreshTokenAsync(token);
        using var client = factory.CreateClient();

        var response = await client.PostAsJsonAsync("/api/auth/refresh", new { refreshToken = token });

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task CurrentUser_RequiresAuthentication_AndUserListingRequiresAdminRole()
    {
        using var anonymous = factory.CreateClient();
        var currentUser = await anonymous.GetAsync("/api/users/me");
        Assert.Equal(HttpStatusCode.Unauthorized, currentUser.StatusCode);

        var alice = await factory.RegisterAndLoginAsync("alice");
        using var regularUserClient = factory.AuthenticatedClient(alice.AccessToken!);
        var forbiddenList = await regularUserClient.GetAsync("/api/users");
        Assert.Equal(HttpStatusCode.Forbidden, forbiddenList.StatusCode);

        var admin = await factory.CreateDatabaseUserAsync("admin", role: "Admin");
        var adminLogin = await factory.LoginAsync(admin.Email, admin.Password);
        using var adminClient = factory.AuthenticatedClient(adminLogin.Token);
        var adminList = await adminClient.GetAsync("/api/users");

        Assert.Equal(HttpStatusCode.OK, adminList.StatusCode);
        var users = await adminList.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(JsonValueKind.Array, users.ValueKind);
        Assert.True(users.GetArrayLength() > 0);
        foreach (var user in users.EnumerateArray())
        {
            Assert.False(user.TryGetProperty("passwordHash", out _));
            Assert.False(user.TryGetProperty("token", out _));
            Assert.False(user.TryGetProperty("refreshToken", out _));
        }
    }
}
