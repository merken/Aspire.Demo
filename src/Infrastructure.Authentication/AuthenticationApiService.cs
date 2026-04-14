using System.Text.Json;
using Microsoft.Extensions.Logging;

namespace Infrastructure.Authentication;

internal class AuthenticationResponse
{
    public string AccessToken { get; set; }
}

public class AuthenticationApiService(
    IHttpClientFactory httpClientFactory,
    IHttpRetryOperator retryOperator,
    ILogger<AuthenticationApiService> logger)
    : IAuthenticationService
{
    private readonly HttpClient _client = httpClientFactory.CreateClient("AuthenticationApi");

    public async Task<bool> IsHealthy()
    {
        var response = await _client.GetAsync("/health");
        return response.IsSuccessStatusCode;
    }

    public async Task<LoginResponse> GetAccessToken(LoginRequest request)
    {
        using var scope = logger.BeginScope("Calling Authentication API for user {Username}", request.Username);

        var loginObject = JsonSerializer.Serialize(new
        {
            username = request.Username,
            password = request.Password,
        });

        var payload = new StringContent(loginObject);

        HttpResponseMessage response =
            await retryOperator.ExecuteAsync(async (token) =>
                    await _client.PostAsync("/auth", payload).ConfigureAwait(false),
                RetryOptions.Default).ConfigureAwait(false) ??
            throw new NullReferenceException(
                $"{nameof(AuthenticationApiService)} - Failed to call the authentication API"
            );

        if (!response.IsSuccessStatusCode)
            return new LoginResponse(String.Empty, false);

        var content = await response.Content.ReadAsStringAsync();
        AuthenticationResponse? authenticationResponse =
            System.Text.Json.JsonSerializer.Deserialize<AuthenticationResponse>(content,
                JsonSerializerOptions.Web) ?? null;

        if (string.IsNullOrWhiteSpace(authenticationResponse?.AccessToken))
            return new LoginResponse(String.Empty, false);

        logger.LogInformation("Successfully retrieved access token");

        return new LoginResponse(authenticationResponse.AccessToken, true);
    }
}