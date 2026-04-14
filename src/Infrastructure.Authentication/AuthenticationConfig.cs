namespace Infrastructure.Authentication;

public class AuthenticationConfig
{
    public string BaseUrl { get; set; }

    public const string SectionName = "Authentication";

    public void Validate()
    {
        if (string.IsNullOrWhiteSpace(BaseUrl))
        {
            throw new ArgumentException("BaseUrl is required");
        }
    }
}