using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using TaskManager.Application.Auth;

namespace TaskManager.Api.Tests.Integration;

internal static class ApiClientExtensions
{
    public const string Password = "correct-horse";

    public static readonly JsonSerializerOptions ApiJsonOptions = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() },
    };

    public static string UniqueEmail() => $"user-{Guid.NewGuid():N}@example.com";

    public static async Task<HttpClient> CreateClientForNewUserAsync(this ApiFactory factory)
    {
        var client = factory.CreateClient();
        var email = UniqueEmail();

        var registration = await client.PostAsJsonAsync("/api/auth/register", new RegisterRequest("Test User", email, Password));
        registration.EnsureSuccessStatusCode();

        var login = await client.PostAsJsonAsync("/api/auth/login", new LoginRequest(email, Password));
        login.EnsureSuccessStatusCode();

        var session = await login.ReadAsync<LoginResponse>();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", session.AccessToken);

        return client;
    }

    public static Task<HttpResponseMessage> PostJsonAsync(this HttpClient client, string url, string json) =>
        client.PostAsync(url, new StringContent(json, Encoding.UTF8, "application/json"));

    public static async Task<T> ReadAsync<T>(this HttpResponseMessage response)
    {
        var body = await response.Content.ReadFromJsonAsync<T>(ApiJsonOptions);

        return body ?? throw new InvalidOperationException("The response body was empty.");
    }
}
