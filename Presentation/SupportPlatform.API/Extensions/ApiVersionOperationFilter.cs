using Microsoft.OpenApi.Models;
using Swashbuckle.AspNetCore.SwaggerGen;

namespace SupportPlatform.API.Extensions;

public class ApiVersionOperationFilter : IOperationFilter
{
    public void Apply(OpenApiOperation operation, OperationFilterContext context)
    {
        if (operation.Parameters is null || operation.Parameters.Count == 0)
        {
            return;
        }

        var versionParameter = operation.Parameters
            .FirstOrDefault(p => p.Name.Equals("version", StringComparison.OrdinalIgnoreCase)
                                 && p.In == ParameterLocation.Path);

        if (versionParameter is not null)
        {
            versionParameter.Description = "The requested API version (e.g. 1.0).";
            versionParameter.Required = true;
        }
    }
}
