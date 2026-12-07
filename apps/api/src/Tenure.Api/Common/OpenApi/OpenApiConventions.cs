using System.ComponentModel;
using System.Reflection;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.Json.Serialization.Metadata;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.OpenApi;
using Microsoft.OpenApi;
using Tenure.Api.Common.Auth;
using Tenure.Api.Common.Endpoints;
using Tenure.Api.Common.Export;
using Tenure.Api.Features.Organization.Domain;

namespace Tenure.Api.Common.OpenApi;

/// <summary>
/// The OpenAPI conventions of 05-architecture.md §5.5: unique schema names (API-66), required and
/// nullable members (API-67), the <c>x-tenure-policy</c> extension (API-26, API-69), the
/// currency list on members marked <see cref="CurrencyCodeAttribute"/>, the camelCase values of
/// every query enum (API-61, <see cref="QueryEnums"/>), and the problem body of every failure
/// (<see cref="ProblemResponses"/>, §3.5).
/// </summary>
public static class OpenApiConventions
{
    public const string PolicyExtension = "x-tenure-policy";
    public const string Anonymous = "anonymous";

    public static void Configure(OpenApiOptions options)
    {
        options.OpenApiVersion = OpenApiSpecVersion.OpenApi3_1;
        options.CreateSchemaReferenceId = SchemaName;
        options.AddSchemaTransformer(MarkRequiredAndNullable);
        options.AddSchemaTransformer(ListCurrencies);
        options.AddOperationTransformer(
            (operation, context, _) =>
            {
                operation.Extensions ??= new Dictionary<string, IOpenApiExtension>(
                    StringComparer.Ordinal
                );
                operation.Extensions[PolicyExtension] = new JsonNodeExtension(
                    JsonValue.Create(
                        PolicyOf(context.Description.ActionDescriptor.EndpointMetadata)
                    )
                );
                return Task.CompletedTask;
            }
        );
        options.AddOperationTransformer(CamelCaseQueryNames);
        options.AddOperationTransformer(ListQueryEnums);
        options.AddOperationTransformer(ListExportFormats);
        options.AddOperationTransformer(ProblemResponses.Describe);
        options.AddDocumentTransformer(ProblemResponses.AddSchemas);
    }

    /// <summary>The policy name an endpoint declares, or <c>anonymous</c>.</summary>
    public static string PolicyOf(IEnumerable<object> metadata)
    {
        var list = metadata.ToList();
        if (list.OfType<IAllowAnonymous>().Any())
        {
            return Anonymous;
        }

        // An endpoint may narrow its group's policy (API-23); the last declaration is the narrowest.
        return list.OfType<IAuthorizeData>().LastOrDefault()?.Policy ?? Policies.SignedIn;
    }

    /// <summary>
    /// A nested record is named after its declaring class plus its own name
    /// (<c>CreateDepartment.Request</c> → <c>CreateDepartmentRequest</c>); generic arguments are
    /// appended after "Of" (<c>PagedResponseOfListDepartmentsItem</c>).
    /// </summary>
    public static string? SchemaName(JsonTypeInfo typeInfo)
    {
        if (OpenApiOptions.CreateDefaultSchemaReferenceId(typeInfo) is null)
        {
            return null;
        }

        return NameOf(typeInfo.Type);
    }

    private static string NameOf(Type type)
    {
        var name = type.Name;
        var tick = name.IndexOf('`', StringComparison.Ordinal);
        if (tick >= 0)
        {
            name = name[..tick];
        }

        if (type.IsNested && type.DeclaringType is { } declaring)
        {
            name = NameOf(declaring) + name;
        }

        if (type.IsGenericType)
        {
            name += "Of" + string.Concat(type.GetGenericArguments().Select(NameOf));
        }

        return name;
    }

    /// <summary>
    /// Query parameters are camelCase on the wire (API-57 to API-59). The members of an
    /// <c>[AsParameters]</c> record keep their C# names in the document, so they are renamed here,
    /// once for every list; binding is unaffected, because query keys bind case-insensitively.
    /// </summary>
    private static Task CamelCaseQueryNames(
        OpenApiOperation operation,
        OpenApiOperationTransformerContext context,
        CancellationToken ct
    )
    {
        foreach (var parameter in operation.Parameters?.OfType<OpenApiParameter>() ?? [])
        {
            if (parameter is { In: ParameterLocation.Query, Name: { } name })
            {
                parameter.Name = JsonNamingPolicy.CamelCase.ConvertName(name);
            }
        }

        return Task.CompletedTask;
    }

    private static Task MarkRequiredAndNullable(
        OpenApiSchema schema,
        OpenApiSchemaTransformerContext context,
        CancellationToken ct
    )
    {
        if (context.JsonTypeInfo.Kind != JsonTypeInfoKind.Object || schema.Properties is null)
        {
            return Task.CompletedTask;
        }

        var nullability = new NullabilityInfoContext();
        foreach (var property in context.JsonTypeInfo.Properties)
        {
            if (!schema.Properties.TryGetValue(property.Name, out var member))
            {
                continue;
            }

            if (IsNullable(property, nullability))
            {
                if (
                    member is OpenApiSchema inline
                    && inline.Type is { } type
                    && !type.HasFlag(JsonSchemaType.Null)
                )
                {
                    inline.Type = type | JsonSchemaType.Null;
                }
            }
            else
            {
                schema.Required ??= new HashSet<string>(StringComparer.Ordinal);
                schema.Required.Add(property.Name);
            }
        }

        return Task.CompletedTask;
    }

    private static Task ListCurrencies(
        OpenApiSchema schema,
        OpenApiSchemaTransformerContext context,
        CancellationToken ct
    )
    {
        if (context.JsonTypeInfo.Kind != JsonTypeInfoKind.Object || schema.Properties is null)
        {
            return Task.CompletedTask;
        }

        foreach (var property in context.JsonTypeInfo.Properties)
        {
            var marked = property.AttributeProvider?.IsDefined(
                typeof(CurrencyCodeAttribute),
                inherit: false
            ) ?? false;
            if (
                marked
                && schema.Properties.TryGetValue(property.Name, out var member)
                && member is OpenApiSchema inline
            )
            {
                // Sorted, so the document stays byte-identical between builds (API-65).
                inline.Enum =
                [
                    .. Currencies
                        .Allowed.Order(StringComparer.Ordinal)
                        .Select(code => (JsonNode)JsonValue.Create(code)),
                ];
            }
        }

        return Task.CompletedTask;
    }

    // The generator lists a query enum's C# names with no type; the contract lists the camelCase
    // values that QueryEnums binds (API-61, D78), inline, so each operation's generated client
    // gets its own union of strings. An enum's [Description] describes its parameter.
    private static Task ListQueryEnums(
        OpenApiOperation operation,
        OpenApiOperationTransformerContext context,
        CancellationToken ct
    )
    {
        var enums = new Dictionary<string, Type>(StringComparer.Ordinal);
        foreach (var description in context.Description.ParameterDescriptions)
        {
            if (QueryEnums.EnumOf(description.Type) is { } enumType)
            {
                enums[JsonNamingPolicy.CamelCase.ConvertName(description.Name)] = enumType;
            }
        }

        foreach (var parameter in operation.Parameters?.OfType<OpenApiParameter>() ?? [])
        {
            if (
                parameter
                    is { In: ParameterLocation.Query, Name: { } name, Schema: OpenApiSchema schema }
                && enums.TryGetValue(name, out var enumType)
            )
            {
                schema.Type = JsonSchemaType.String;
                schema.Enum =
                [
                    .. QueryEnums.WireValues(enumType).Select(v => (JsonNode)JsonValue.Create(v)),
                ];
                parameter.Description ??= enumType
                    .GetCustomAttribute<DescriptionAttribute>()
                    ?.Description;
            }
        }

        return Task.CompletedTask;
    }

    // A parameter bound with TryParse is described as a plain string; the generated client gets
    // the union of the formats instead.
    private static Task ListExportFormats(
        OpenApiOperation operation,
        OpenApiOperationTransformerContext context,
        CancellationToken ct
    )
    {
        var names = context
            .Description.ParameterDescriptions.Where(p => p.Type == typeof(ExportFormat))
            .Select(p => JsonNamingPolicy.CamelCase.ConvertName(p.Name))
            .ToHashSet(StringComparer.Ordinal);
        foreach (var parameter in operation.Parameters?.OfType<OpenApiParameter>() ?? [])
        {
            if (
                parameter is { Name: { } name, Schema: OpenApiSchema schema }
                && names.Contains(name)
            )
            {
                schema.Type = JsonSchemaType.String;
                schema.Enum =
                [
                    .. ExportFormat.All.Select(f => (JsonNode)JsonValue.Create(f.Value)),
                ];
                parameter.Description ??=
                    "The file format of the export (05-architecture.md API-64).";
            }
        }

        return Task.CompletedTask;
    }

    private static bool IsNullable(JsonPropertyInfo property, NullabilityInfoContext context)
    {
        if (Nullable.GetUnderlyingType(property.PropertyType) is not null)
        {
            return true;
        }

        if (property.PropertyType.IsValueType)
        {
            return false;
        }

        return property.AttributeProvider switch
        {
            PropertyInfo info => context.Create(info).ReadState != NullabilityState.NotNull,
            FieldInfo info => context.Create(info).ReadState != NullabilityState.NotNull,
            _ => property.IsGetNullable,
        };
    }
}
