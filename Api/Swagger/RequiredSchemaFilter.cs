using Microsoft.OpenApi;
using Swashbuckle.AspNetCore.SwaggerGen;

namespace Messenger.Api.Swagger;

public class RequiredSchemaFilter : ISchemaFilter
{
    public void Apply(IOpenApiSchema schema, SchemaFilterContext context)
    {
        if (schema is not OpenApiSchema openApiSchema || openApiSchema.Properties is null)
            return;

        openApiSchema.Required ??= new HashSet<string>();

        foreach (var prop in openApiSchema.Properties)
        {
            if (!openApiSchema.Required.Contains(prop.Key))
                openApiSchema.Required.Add(prop.Key);
        }
    }
}
