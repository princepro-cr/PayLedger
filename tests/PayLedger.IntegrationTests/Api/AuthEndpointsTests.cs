using System.Net;
using System.Net.Http.Json;
using PayLedger.Application.Auth;
using PayLedger.IntegrationTests.TestSupport;
using Shouldly;

namespace PayLedger.IntegrationTests.Api;

[Collection(ApiCollection.Name)]
public class AuthEndpointsTests(ApiFactory factory)
{
    private readonly HttpClient _client = factory.CreateClient();

    [Fact]
    public async Task Wallets_without_token_returns_401()
    {
        var response = await _client.GetAsync("/api/v1/wallets");

        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Register_then_login_returns_a_token()
    {
        var email = $"{Guid.NewGuid():N}@test.local";   // unique per run
        const string password = "Sup3r-Secret-Pass";

        var register = await _client.PostAsJsonAsync("/api/v1/auth/register",
            new RegisterRequest(email, "Test User", password));
        register.StatusCode.ShouldBe(HttpStatusCode.Created);

        var login = await _client.PostAsJsonAsync("/api/v1/auth/login",
            new LoginRequest(email, password));
        login.StatusCode.ShouldBe(HttpStatusCode.OK);

        var body = await login.Content.ReadFromJsonAsync<AuthResponse>();
        body.ShouldNotBeNull();
        body.AccessToken.ShouldNotBeNullOrWhiteSpace();
        body.Email.ShouldBe(email);
    }

    [Fact]
    public async Task Login_with_wrong_password_returns_401()
    {
        var response = await _client.PostAsJsonAsync("/api/v1/auth/login",
            new LoginRequest("nobody@test.local", "wrong-password-123"));

        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }
}