namespace Kooshi.Integration.TestApi.Features.Hackathon.BankOfCyprus;

public sealed class BankOfCyprusOptions
{
    public const string SectionName = "BankOfCyprus";

    public string? BaseUrl { get; init; }
    public string? ClientId { get; init; }
    public string? ClientSecret { get; init; }
    public string? RedirectUri { get; init; }
}
