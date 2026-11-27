using Kooshi.Integration.TestApi.Features.Hackathon.MockCards;
using Xunit;

namespace Kooshi.Integration.TestApi.Tests;

public sealed class DemoCardsOptionsTests
{
    [Fact]
    public void Demo_routes_require_an_explicitly_enabled_environment_and_key()
    {
        var options = new DemoCardsOptions
        {
            Enabled = true,
            ApiKey = "demo-key",
            EnabledEnvironments = ["Development"]
        };

        Assert.True(options.IsEnabledFor("Development"));
        Assert.False(options.IsEnabledFor("Production"));
        Assert.False(new DemoCardsOptions { Enabled = true, EnabledEnvironments = ["Development"] }.IsEnabledFor("Development"));
    }
}
