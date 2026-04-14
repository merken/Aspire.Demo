// Intellectual property of Atlas Copco Group
// This file is owned and copyrighted by the Atlas Copco Group.

using Aspire.Tests.Infrastructure;

namespace Aspire.Tests.Api;

[TestClass]
[TestCategory("AspireTests")]
public class FunctionTests
{
    [TestMethod]
    public async Task Health()
    {
        var result = await DistributedApplicationTestSetup.FunctionDriver.GetHealth();
        result.EnsureSuccessStatusCode();
        DistributedApplicationTestSetup.App.EnsureNoErrorsLogged();
    }
}