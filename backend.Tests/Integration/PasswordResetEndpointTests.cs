using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.RegularExpressions;
using backend.Application.Common.Security;
using backend.Application.Interfaces.Services;
using backend.Domain.Entities;
using backend.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace backend.Tests.Integration;

// Forgot password, reset password and change password, through the real endpoints.
// forgot-password is rate limited per IP, and every test shares one IP, so only two tests call it over HTTP.
// The others use the service directly.
[Collection(ApiCollection.Name)]
public class PasswordResetEndpointTests : IAsyncLifetime
{
    private const string OldPassword = "OldPassword1";
    private const string NewPassword = "NewPassword2";

    private readonly ApiTestFactory _factory;

    private Guid _userId;
    private string _email = string.Empty;

    public PasswordResetEndpointTests(ApiTestFactory factory) => _factory = factory;

    // Runs before each test: a verified, active user whose password is OldPassword.
    public async Task InitializeAsync()
    {
        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var hasher = scope.ServiceProvider.GetRequiredService<IPasswordHasher>();

        _email = $"reset.tester.{Guid.NewGuid():N}@example.com";
        var user = new User
        {
            FullName = "Reset Tester",
            Email = _email,
            PasswordHash = hasher.Hash(OldPassword),
            IsEmailVerified = true,
            EmailVerifiedAtUtc = DateTime.UtcNow,
        };

        db.Users.Add(user);
        await db.SaveChangesAsync();
        _userId = user.Id;
    }

    // Deleting the user also deletes its tokens (cascade).
    public async Task DisposeAsync()
    {
        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        await db.Users.Where(u => u.Id == _userId).ExecuteDeleteAsync();
    }

    [Fact]
    public async Task Forgot_password_gives_the_same_answer_for_an_unknown_email()
    {
        using var client = _factory.CreateClient();
        var unknown = $"nobody.{Guid.NewGuid():N}@example.com";

        var response = await client.PostAsJsonAsync("/api/v1/auth/forgot-password", new { email = unknown });

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Contains("If an account exists", await MessageOf(response));
        Assert.Empty(_factory.Emails.SentTo(unknown));
    }

    [Fact]
    public async Task Full_reset_changes_the_password_and_logs_out_every_session()
    {
        using var client = _factory.CreateClient();

        // A session that exists before the reset.
        var login = await Login(client, OldPassword);
        Assert.Equal(HttpStatusCode.OK, login.StatusCode);
        var oldRefreshCookie = RefreshCookieOf(login);

        var forgot = await client.PostAsJsonAsync("/api/v1/auth/forgot-password", new { email = _email });
        Assert.Equal(HttpStatusCode.OK, forgot.StatusCode);
        var token = LatestResetToken();

        var reset = await client.PostAsJsonAsync("/api/v1/auth/reset-password", new { token, newPassword = NewPassword });
        Assert.Equal(HttpStatusCode.OK, reset.StatusCode);

        // The old password stops working and the new one works.
        Assert.Equal(HttpStatusCode.Unauthorized, (await Login(client, OldPassword)).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await Login(client, NewPassword)).StatusCode);

        // The session from before the reset can't be refreshed any more.
        using var oldSession = _factory.CreateClient();
        var refresh = new HttpRequestMessage(HttpMethod.Post, "/api/v1/auth/refresh");
        refresh.Headers.Add("Cookie", oldRefreshCookie);
        Assert.Equal(HttpStatusCode.Unauthorized, (await oldSession.SendAsync(refresh)).StatusCode);

        // The link works only once.
        var again = await client.PostAsJsonAsync("/api/v1/auth/reset-password", new { token, newPassword = "AnotherOne3" });
        Assert.Equal(HttpStatusCode.BadRequest, again.StatusCode);
    }

    [Fact]
    public async Task Asking_again_makes_the_older_link_stop_working()
    {
        using (var scope = _factory.Services.CreateScope())
        {
            await scope.ServiceProvider.GetRequiredService<IAuthService>().ForgotPasswordAsync(_email);
        }
        var first = LatestResetToken();

        using (var scope = _factory.Services.CreateScope())
        {
            await scope.ServiceProvider.GetRequiredService<IAuthService>().ForgotPasswordAsync(_email);
        }
        var second = LatestResetToken();

        using var client = _factory.CreateClient();
        var old = await client.PostAsJsonAsync("/api/v1/auth/reset-password", new { token = first, newPassword = NewPassword });
        Assert.Equal(HttpStatusCode.BadRequest, old.StatusCode);

        var latest = await client.PostAsJsonAsync("/api/v1/auth/reset-password", new { token = second, newPassword = NewPassword });
        Assert.Equal(HttpStatusCode.OK, latest.StatusCode);
    }

    [Fact]
    public async Task An_expired_link_is_rejected()
    {
        // Saved straight to the database, already expired.
        const string token = "expired-test-token";
        using (var scope = _factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            db.PasswordResetTokens.Add(new PasswordResetToken
            {
                UserId = _userId,
                TokenHash = TokenHelper.HashToken(token + _userId),
                ExpiresAtUtc = DateTime.UtcNow.AddMinutes(-1),
            });
            await db.SaveChangesAsync();
        }

        using var client = _factory.CreateClient();
        var response = await client.PostAsJsonAsync("/api/v1/auth/reset-password", new { token = token + _userId, newPassword = NewPassword });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await Login(client, OldPassword)).StatusCode);
    }

    [Fact]
    public async Task A_weak_new_password_is_rejected()
    {
        using var client = _factory.CreateClient();

        var response = await client.PostAsJsonAsync("/api/v1/auth/reset-password", new { token = "anything", newPassword = "short" });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Contains("8", await MessageOf(response));
    }

    [Fact]
    public async Task Change_password_needs_the_current_password()
    {
        using var client = await LoggedInClient();

        var response = await client.PostAsJsonAsync("/api/v1/auth/change-password",
            new { currentPassword = "WrongPassword9", newPassword = NewPassword });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Contains("Current password is incorrect", await MessageOf(response));
    }

    [Fact]
    public async Task Change_password_works_and_logs_out_other_sessions()
    {
        // Another device that logged in earlier.
        using var otherDevice = _factory.CreateClient();
        var otherLogin = await Login(otherDevice, OldPassword);
        var otherCookie = RefreshCookieOf(otherLogin);

        using var client = await LoggedInClient();
        var response = await client.PostAsJsonAsync("/api/v1/auth/change-password",
            new { currentPassword = OldPassword, newPassword = NewPassword });

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        // This session got a fresh refresh cookie, so it stays signed in.
        Assert.False(string.IsNullOrEmpty(RefreshCookieOf(response)));

        var refresh = new HttpRequestMessage(HttpMethod.Post, "/api/v1/auth/refresh");
        refresh.Headers.Add("Cookie", otherCookie);
        Assert.Equal(HttpStatusCode.Unauthorized, (await otherDevice.SendAsync(refresh)).StatusCode);

        Assert.Equal(HttpStatusCode.OK, (await Login(otherDevice, NewPassword)).StatusCode);
    }

    [Fact]
    public async Task Change_password_without_logging_in_is_rejected()
    {
        using var client = _factory.CreateClient();

        var response = await client.PostAsJsonAsync("/api/v1/auth/change-password",
            new { currentPassword = OldPassword, newPassword = NewPassword });

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    private Task<HttpResponseMessage> Login(HttpClient client, string password) =>
        client.PostAsJsonAsync("/api/v1/auth/login", new { email = _email, password });

    private async Task<HttpClient> LoggedInClient()
    {
        var client = _factory.CreateClient();
        var login = await Login(client, OldPassword);
        using var json = JsonDocument.Parse(await login.Content.ReadAsStringAsync());
        var accessToken = json.RootElement.GetProperty("data").GetProperty("accessToken").GetString();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);
        return client;
    }

    // The token from the newest reset email sent to this test's user.
    private string LatestResetToken()
    {
        var email = _factory.Emails.SentTo(_email).Last(e => e.Subject == "Reset your password");
        return Regex.Match(email.HtmlBody, @"reset-password\?token=([^""<\s]+)").Groups[1].Value;
    }

    // "refreshToken=..." from the Set-Cookie header, ready to send back in a Cookie header.
    private static string RefreshCookieOf(HttpResponseMessage response) =>
        response.Headers.TryGetValues("Set-Cookie", out var cookies)
            ? cookies.First(c => c.StartsWith("refreshToken=")).Split(';')[0]
            : string.Empty;

    private static async Task<string> MessageOf(HttpResponseMessage response)
    {
        using var json = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        return json.RootElement.GetProperty("message").GetString() ?? string.Empty;
    }
}
