using Kooshi.Integration.TestApi.Features.Hackathon.MockCards;
using Xunit;

namespace Kooshi.Integration.TestApi.Tests;

public sealed class DemoCustomerSessionServiceTests
{
    [Fact]
    public void Valid_fictional_credentials_issue_a_customer_bound_session()
    {
        var service = new DemoCustomerSessionService();

        Assert.True(service.TryLogin(new DemoCustomerLoginRequest("elena.demo", "Elena-Only-2026!"), out var session));
        Assert.NotNull(session);
        Assert.True(session!.ExpiresAtUtc > DateTimeOffset.UtcNow);
        Assert.True(service.TryGetCustomerId(session.SessionToken, out var customerId));
        Assert.Equal("demo-elena", customerId);
    }

    [Fact]
    public void Invalid_credentials_do_not_issue_a_session()
    {
        var service = new DemoCustomerSessionService();

        Assert.False(service.TryLogin(new DemoCustomerLoginRequest("elena.demo", "wrong-password"), out var session));
        Assert.Null(session);
    }
}
