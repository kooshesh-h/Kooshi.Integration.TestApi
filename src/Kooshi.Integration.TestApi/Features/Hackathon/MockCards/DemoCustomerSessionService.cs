using System.Collections.Concurrent;
using System.Security.Cryptography;
using System.Text;

namespace Kooshi.Integration.TestApi.Features.Hackathon.MockCards;

/// <summary>Isolated, in-memory authentication for fictional hackathon customers. It never calls Bank of Cyprus.</summary>
public sealed class DemoCustomerSessionService : IDemoCustomerSessionService
{
    private static readonly TimeSpan SessionLifetime = TimeSpan.FromMinutes(15);
    private static readonly DemoCustomer[] Customers =
    [
        new("demo-elena", "elena.demo", "Elena-Only-2026!"),
        new("demo-andreas", "andreas.demo", "Andreas-Only-2026!")
    ];
    private readonly ConcurrentDictionary<string, Session> _sessions = new(StringComparer.Ordinal);

    public bool TryLogin(DemoCustomerLoginRequest request, out DemoCustomerLoginResponse? session)
    {
        session = null;
        if (string.IsNullOrWhiteSpace(request.Username) || string.IsNullOrWhiteSpace(request.Password)) return false;

        var customer = Customers.SingleOrDefault(candidate =>
            FixedTimeEquals(candidate.Username, request.Username) && FixedTimeEquals(candidate.Password, request.Password));
        if (customer is null) return false;

        var token = Convert.ToHexString(RandomNumberGenerator.GetBytes(32));
        var expiresAtUtc = DateTimeOffset.UtcNow.Add(SessionLifetime);
        _sessions[token] = new Session(customer.Id, expiresAtUtc);
        session = new DemoCustomerLoginResponse(token, expiresAtUtc);
        return true;
    }

    public bool TryGetCustomerId(string? sessionToken, out string? customerId)
    {
        customerId = null;
        if (string.IsNullOrWhiteSpace(sessionToken) || !_sessions.TryGetValue(sessionToken, out var session)) return false;
        if (session.ExpiresAtUtc <= DateTimeOffset.UtcNow)
        {
            _sessions.TryRemove(sessionToken, out _);
            return false;
        }

        customerId = session.CustomerId;
        return true;
    }

    private static bool FixedTimeEquals(string left, string right) =>
        CryptographicOperations.FixedTimeEquals(Encoding.UTF8.GetBytes(left), Encoding.UTF8.GetBytes(right));

    private sealed record DemoCustomer(string Id, string Username, string Password);
    private sealed record Session(string CustomerId, DateTimeOffset ExpiresAtUtc);
}
