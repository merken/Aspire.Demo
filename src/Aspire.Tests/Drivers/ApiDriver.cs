// Intellectual property of Atlas Copco Group
// This file is owned and copyrighted by the Atlas Copco Group.

#pragma warning disable CA1812

namespace Aspire.Tests.Drivers;

public class ApiDriver(HttpClient apiClient)
{
    public async Task<HttpResponseMessage> GetHealth()
    {
        var response = await apiClient.GetAsync("/health");
        return response;
    }

    public async Task<HttpResponseMessage> Login(string username, string password)
    {
        var formData = new MultipartFormDataContent();
        formData.Add(new StringContent(username), "username");
        formData.Add(new StringContent(password), "password");

        var response = await apiClient.PostAsync("auth/login", formData);
        return response;
    }

    public async Task<HttpResponseMessage> WeatherForecast(string location, string? accessToken)
    {
        var message = new HttpRequestMessage(HttpMethod.Get, $"weatherforecast?location={location}");
        message.Headers.Authorization = new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", accessToken);

        var response = await apiClient.SendAsync(message);
        return response;
    }
}