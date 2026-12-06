using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Mvc;
using TaskManager.Application.Auth;

namespace TaskManager.Api.Tests.Integration;

[Collection(ApiCollection.Name)]
[Trait("Category", "SqlServer")]
public class AuthEndpointsTests(ApiFactory factory)
{
    private const string Password = ApiClientExtensions.Password;
    private const string InvalidCredentialsMessage = "Invalid email or password.";

    private readonly HttpClient _client = factory.CreateClient();

    [Fact]
    public async Task Register_ThenLogin_ThenMe_ReturnsTheStoredUser()
    {
        var email = ApiClientExtensions.UniqueEmail();

        var registration = await _client.PostAsJsonAsync("/api/auth/register", new RegisterRequest("Ada Lovelace", email, Password));
        Assert.Equal(HttpStatusCode.Created, registration.StatusCode);
        var registered = await registration.ReadAsync<UserResponse>();

        var login = await LoginAsync(email, Password);
        Assert.Equal(HttpStatusCode.OK, login.StatusCode);
        var session = await login.ReadAsync<LoginResponse>();
        Assert.True(session.ExpiresAt > DateTime.UtcNow);

        using var meRequest = new HttpRequestMessage(HttpMethod.Get, "/api/auth/me");
        meRequest.Headers.Authorization = new AuthenticationHeaderValue("Bearer", session.AccessToken);
        var me = await _client.SendAsync(meRequest);

        Assert.Equal(HttpStatusCode.OK, me.StatusCode);
        Assert.Equal(new UserResponse(registered.Id, "Ada Lovelace", email), await me.ReadAsync<UserResponse>());
    }

    [Fact]
    public async Task Register_WithInvalidData_Returns400WithEveryInvalidField()
    {
        var response = await _client.PostAsJsonAsync("/api/auth/register", new RegisterRequest("", "not-an-email", "short"));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
        var problem = await response.ReadAsync<ValidationProblemDetails>();
        Assert.Equal(["email", "name", "password"], problem.Errors.Keys.Order());
    }

    [Fact]
    public async Task Register_WithoutAnyField_Returns400WithTheSameErrorsAsBlankFields()
    {
        var response = await _client.PostJsonAsync("/api/auth/register", "{}");

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var problem = await response.ReadAsync<ValidationProblemDetails>();
        Assert.Equal(["email", "name", "password"], problem.Errors.Keys.Order());
        Assert.Equal(["Name is required."], problem.Errors["name"]);
    }

    [Fact]
    public async Task Register_WithAnEmailAlreadyInUse_Returns409()
    {
        var email = await RegisterAsync();

        var response = await _client.PostAsJsonAsync(
            "/api/auth/register",
            new RegisterRequest("Another Ada", email.ToUpperInvariant(), Password));

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
    }

    [Fact]
    public async Task Login_WithWrongPassword_Returns401()
    {
        var email = await RegisterAsync();

        var response = await LoginAsync(email, "wrong-password");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        Assert.Equal(InvalidCredentialsMessage, (await response.ReadAsync<ProblemDetails>()).Detail);
    }

    [Fact]
    public async Task Login_WithUnknownEmail_Returns401WithTheSameMessageAsAWrongPassword()
    {
        var response = await LoginAsync(ApiClientExtensions.UniqueEmail(), Password);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        Assert.Equal(InvalidCredentialsMessage, (await response.ReadAsync<ProblemDetails>()).Detail);
    }

    [Fact]
    public async Task Login_WithoutCredentials_Returns401()
    {
        var response = await _client.PostJsonAsync("/api/auth/login", "{}");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    private async Task<string> RegisterAsync()
    {
        var email = ApiClientExtensions.UniqueEmail();

        var registration = await _client.PostAsJsonAsync("/api/auth/register", new RegisterRequest("Ada", email, Password));
        registration.EnsureSuccessStatusCode();

        return email;
    }

    private Task<HttpResponseMessage> LoginAsync(string email, string password) =>
        _client.PostAsJsonAsync("/api/auth/login", new LoginRequest(email, password));
}
