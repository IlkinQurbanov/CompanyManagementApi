using System.ComponentModel.DataAnnotations;
using System.Globalization;
using System.Reflection;
using Microsoft.OpenApi.Models;
using Swashbuckle.AspNetCore.SwaggerGen;

namespace CompanyManagement.API.Filters;

/// <summary>
/// Record-larda annotation-lar property-də yox, konstruktor parametrindədir və
/// Swashbuckle onları görmür. Bu filtr həmin metadata-nı sxemə köçürür.
/// </summary>
public sealed class RecordValidationSchemaFilter : ISchemaFilter
{
    public void Apply(OpenApiSchema schema, SchemaFilterContext context)
    {
        if (schema.Properties is null || schema.Properties.Count == 0)
            return;

        var constructor = context.Type.GetConstructors().FirstOrDefault();
        if (constructor is null)
            return;

        foreach (var parameter in constructor.GetParameters())
        {
            var key = schema.Properties.Keys.FirstOrDefault(
                k => string.Equals(k, parameter.Name, StringComparison.OrdinalIgnoreCase));

            if (key is null)
                continue;

            var property = schema.Properties[key];

            foreach (var attribute in parameter.GetCustomAttributes<ValidationAttribute>())
            {
                switch (attribute)
                {
                    case RequiredAttribute:
                        property.Nullable = false;
                        if (!schema.Required.Contains(key))
                            schema.Required.Add(key);
                        break;

                    case MaxLengthAttribute max:
                        property.MaxLength = max.Length;
                        break;

                    case MinLengthAttribute min:
                        property.MinLength = min.Length;
                        break;

                    case StringLengthAttribute length:
                        property.MinLength = length.MinimumLength;
                        property.MaxLength = length.MaximumLength;
                        break;

                    case RangeAttribute range:
                        property.Minimum = ToDecimal(range.Minimum);
                        property.Maximum = ToDecimal(range.Maximum);
                        break;

                    case EmailAddressAttribute:
                        property.Format = "email";
                        break;
                }
            }
        }
    }

    private static decimal? ToDecimal(object? value) =>
        decimal.TryParse(value?.ToString(), NumberStyles.Any,
            CultureInfo.InvariantCulture, out var result)
            ? result
            : null;
}
