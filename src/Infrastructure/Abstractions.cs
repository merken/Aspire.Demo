using Domain;

namespace Infrastructure;

public record LoginRequest(string Username, string Password);

public record LoginResponse(string AccessToken, bool IsSuccess);

public interface IAuthenticationService
{
    Task<bool> IsHealthy();
    Task<LoginResponse> GetAccessToken(LoginRequest request);
}

public interface IUserRepository
{
    Task<bool> IsHealthy();
    Task<User?> GetUserByUsername(string username);
}

public interface ILocationRepository
{
    Task<bool> IsHealthy();
    Task<Location?> GetLocationByName(string location);
    Task<Location?> GetLocationById(int id);
    Task<bool> UpdateLocation(Location location);
}

public record WeatherResponse(string ShortDescription, double TemperatureInCelsius);

public interface IWeatherService
{
    Task<bool> IsHealthy();
    Task<WeatherResponse[]?> GetCurrentWeatherForLocation(string location);
}

public interface IStorageService
{
    Task<bool> IsHealthy();
    Task<bool> AddBlob(byte[] data, string containerName, string fileName);
    Task<string?> GetBlob(string containerName, string fileName);
}

public sealed record BusMessage(
    string QueueName,
    string MessageBody,
    Guid MessageId,
    Guid CorrelationId);

public interface IBusClient
{
    Task<bool> IsHealthy();
    Task<bool> SendMessage(BusMessage message);
}

public record RetryOptions(int MaxRetries, TimeSpan Delay, TimeSpan TimeoutAfter, Type[] RetryOnExceptions)
{
    public static RetryOptions Default =>
        new(3, TimeSpan.FromSeconds(1), TimeSpan.FromSeconds(15), [typeof(HttpRequestException)]);
}

public interface IHttpRetryOperator
{
    Task<HttpResponseMessage?> ExecuteAsync(
        Func<CancellationToken, Task<HttpResponseMessage>> func, RetryOptions options);
}