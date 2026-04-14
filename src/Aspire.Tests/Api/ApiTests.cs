// Intellectual property of Atlas Copco Group
// This file is owned and copyrighted by the Atlas Copco Group.

using Aspire.Tests.Infrastructure;

namespace Aspire.Tests.Api;

[TestClass]
[TestCategory("AspireTests")]
public class ApiTests
{
    [TestMethod]
    public async Task Health()
    {
        var result = await DistributedApplicationTestSetup.ApiDriver.GetHealth();
        result.EnsureSuccessStatusCode();
        var response = await result.Content.ReadAsStringAsync();

        DistributedApplicationTestSetup.App.EnsureNoErrorsLogged();
    }

    [TestMethod]
    public async Task Login_Succeeds()
    {
        var result = await DistributedApplicationTestSetup.ApiDriver.Login("maarten.merken@brain2.com", "testpassword");
        result.EnsureSuccessStatusCode();
        var response = await result.Content.ReadAsStringAsync();

        Assert.IsFalse(String.IsNullOrWhiteSpace(response));

        DistributedApplicationTestSetup.App.EnsureNoErrorsLogged();
    }

    [TestMethod]
    public async Task WeatherForecast_Succeeds()
    {
        var result = await DistributedApplicationTestSetup.ApiDriver.Login("maarten.merken@brain2.com", "testpassword");
        result.EnsureSuccessStatusCode();
        var response = await result.Content.ReadAsStringAsync();

        var forecastResponse = await DistributedApplicationTestSetup.ApiDriver.WeatherForecast("Brussels", response);
        var forecastResponseContent = await forecastResponse.Content.ReadAsStringAsync();

        Assert.IsFalse(String.IsNullOrWhiteSpace(forecastResponseContent));

        DistributedApplicationTestSetup.App.EnsureNoErrorsLogged();
    }
}