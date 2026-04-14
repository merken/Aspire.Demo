namespace Infrastructure.WeatherApi;

public class WeatherApiConfig
{
    public string BaseUrl { get; set; }

    public const string SectionName = "WeatherApi";

    public void Validate()
    {
        if (string.IsNullOrWhiteSpace(BaseUrl))
        {
            throw new ArgumentException("BaseUrl is required");
        }
    }
}