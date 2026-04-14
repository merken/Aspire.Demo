// Intellectual property of Atlas Copco Group
// This file is owned and copyrighted by the Atlas Copco Group.

using Aspire.Tests.Drivers;
using Aspire.Tests.Infrastructure;

namespace Aspire.Tests;

[TestClass]
[TestCategory("AspireTests")]
public class PingTests
{
    [TestMethod]
    public async Task PingTest_ReturnsPong()
    {
        await DistributedApplicationTestSetup.ServiceBusDriver.Send(
            new ServiceBusTestMessage(
                "ping",
                "Hello",
                Guid.CreateVersion7(),
                Guid.CreateVersion7()));

        using var cts = new CancellationTokenSource(DistributedApplicationTestSetup.MaxTimeForTest);
        var functionLogs = await DistributedApplicationTestSetup.WaitForFunctionLogs(cts.Token);

        Assert.Contains("Hello", string.Join(",", functionLogs));
        Assert.Contains("PONG", string.Join(",", functionLogs));

        DistributedApplicationTestSetup.App.EnsureNoErrorsLogged();
    }
}
