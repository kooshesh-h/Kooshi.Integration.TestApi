using Microsoft.OpenApi.Models;
using Swashbuckle.AspNetCore.SwaggerGen;

namespace Kooshi.Integration.TestApi.Features.Hackathon.MockCards;

public sealed class DemoCardsSecurityOperationFilter : IOperationFilter
{
    public void Apply(OpenApiOperation operation, OperationFilterContext context)
    {
        var path = context.ApiDescription.RelativePath;
        if (path?.StartsWith("v1/mock/", StringComparison.OrdinalIgnoreCase) != true)
        {
            return;
        }

        operation.Security ??= [];
        var requirement = new OpenApiSecurityRequirement
        {
            [new OpenApiSecurityScheme
            {
                Reference = new OpenApiReference
                {
                    Type = ReferenceType.SecurityScheme,
                    Id = "DemoApiKey"
                }
            }] = []
        };

        if (path.StartsWith("v1/mock/cards", StringComparison.OrdinalIgnoreCase))
        {
            requirement[new OpenApiSecurityScheme
            {
                Reference = new OpenApiReference
                {
                    Type = ReferenceType.SecurityScheme,
                    Id = "DemoCustomerSession"
                }
            }] = [];
        }

        operation.Security.Add(requirement);
    }
}
