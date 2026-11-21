using System.Collections;
using System.Text.Json;
using Microsoft.OpenApi.Models;
using Swashbuckle.AspNetCore.SwaggerGen;

namespace API.RequestHelpers;

/// <summary>
/// Shows the default values of [FromQuery] parameter classes (for example PaginParams.PageIndex = 1,
/// PageSize = 6) in Swagger. Swagger can't see property initializers, so this creates an instance of the
/// class and copies each non-empty property value into the parameter's schema default.
/// </summary>
public class SwaggerQueryDefaultsFilter : IParameterFilter
{
    public void Apply(OpenApiParameter parameter, ParameterFilterContext context)
    {
        if (parameter.In != ParameterLocation.Query || parameter.Schema is null || context.PropertyInfo is null)
            return;

        var containerType = context.ApiParameterDescription.ModelMetadata?.ContainerType
            ?? context.PropertyInfo.ReflectedType;
        if (containerType is null || containerType.IsAbstract || containerType.GetConstructor(Type.EmptyTypes) is null)
            return;

        var value = context.PropertyInfo.GetValue(Activator.CreateInstance(containerType));
        if (value is null || value is "" || (value is ICollection collection && collection.Count == 0))
            return;

        parameter.Schema.Default = OpenApiAnyFactory.CreateFromJson(JsonSerializer.Serialize(value));
    }
}
