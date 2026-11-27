namespace Kooshi.Integration.TestApi.Features.Hackathon.MockCards;

public sealed class DemoApiKeyEndpointFilter(string apiKey) : IEndpointFilter
{
    public ValueTask<object?> InvokeAsync(EndpointFilterInvocationContext context, EndpointFilterDelegate next)
    {
        var suppliedKey = context.HttpContext.Request.Headers["X-Demo-Api-Key"].ToString();
        if (!string.Equals(suppliedKey, apiKey, StringComparison.Ordinal))
        {
            return ValueTask.FromResult<object?>(Results.Problem(
                title: "A valid demo API key is required.",
                statusCode: StatusCodes.Status401Unauthorized));
        }

        return next(context);
    }
}
