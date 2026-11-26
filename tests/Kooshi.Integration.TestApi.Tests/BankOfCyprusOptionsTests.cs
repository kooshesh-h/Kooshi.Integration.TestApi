using Kooshi.Integration.TestApi.Features.Hackathon.BankOfCyprus;
using Xunit;

namespace Kooshi.Integration.TestApi.Tests;

public sealed class BankOfCyprusOptionsTests
{
    [Fact]
    public void Section_name_is_stable_for_environment_configuration()
    {
        Assert.Equal("BankOfCyprus", BankOfCyprusOptions.SectionName);
    }
}
