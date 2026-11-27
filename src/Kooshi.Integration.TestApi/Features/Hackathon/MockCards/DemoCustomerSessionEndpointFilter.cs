namespace Kooshi.Integration.TestApi.Features.Hackathon.MockCards;

public sealed class DemoCustomerSessionEndpointFilter(IDemoCustomerSessionService sessions) : IEndpointFilter
{
    public ValueTask<object?> InvokeAsync(EndpointFilterInvocationContext context, EndpointFilterDelegate next)
    {
        var token = context.HttpContext.Request.Headers["X-Demo-Customer-Session"].ToString();
        if (!sessions.TryGetCustomerId(token, out var customerId))
        {
            return ValueTask.FromResult<object?>(Results.Problem(title: "A valid demo customer session token is required.", statusCode: StatusCodes.Status401Unauthorized));
        }

        context.HttpContext.Items[DemoCustomerSessionEndpointFilterExtensions.CustomerIdItemKey] = customerId;
        return next(context);
    }
}

public static class DemoCustomerSessionEndpointFilterExtensions
{
    public const string CustomerIdItemKey = "DemoCustomerId";

    public static string GetDemoCustomerId(this HttpContext context) => (string)context.Items[CustomerIdItemKey]!;
}
