// Intellectual property of Atlas Copco Group
// This file is owned and copyrighted by the Atlas Copco Group.

#pragma warning disable CA1812

namespace Aspire.Tests.Drivers;

public class FunctionDriver(HttpClient client)
{
    public async Task<HttpResponseMessage> GetHealth()
    {
        var response = await client.GetAsync("");
        return response;
    }
}