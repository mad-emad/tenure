using System.Collections.Concurrent;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Text.Json;
using Microsoft.AspNetCore.Http.Metadata;
using Microsoft.Extensions.Primitives;

namespace Tenure.Api.Common.Endpoints;

/// <summary>
/// An enum taken from the query string binds by its camelCase value in any case, and a number or
/// an unknown value answers 400 <c>common.malformed_request</c> (05-architecture.md API-61,
/// decision D78). Minimal APIs bind an enum only by its C# name, case-sensitively, and accept a
/// number too, so this middleware rewrites each enum query value to its C# name before the
/// endpoint binds it. It covers a direct parameter and a property of an <c>[AsParameters]</c>
/// record, nullable or not, and an array of an enum (<c>?state=active&amp;state=ended</c>), whose
/// every value is rewritten; a module declares a plain enum and writes no binding code.
/// <c>OpenApiConventions</c> lists the same camelCase values in the contract.
/// </summary>
public static class QueryEnums
{
    private static readonly ConditionalWeakTable<Endpoint, Dictionary<string, Type>> ByEndpoint =
    [];

    private static readonly ConcurrentDictionary<Type, Dictionary<string, string>> Names = new();

    /// <summary>
    /// Runs last before the endpoint, so a caller who may not reach it is refused for that first,
    /// as binding would be.
    /// </summary>
    public static IApplicationBuilder UseQueryEnums(this IApplicationBuilder app) =>
        app.Use(
            (context, next) =>
            {
                if (context.GetEndpoint() is { } endpoint && context.Request.Query.Count > 0)
                {
                    var enums = ByEndpoint.GetValue(endpoint, QueryEnumsOf);
                    if (enums.Count > 0)
                    {
                        Rewrite(context.Request, enums);
                    }
                }

                return next(context);
            }
        );

    /// <summary>The enum a query parameter of this type binds, alone or as an array, or null.</summary>
    public static Type? EnumOf(Type type)
    {
        var single = type.IsArray ? type.GetElementType()! : type;
        return (Nullable.GetUnderlyingType(single) ?? single) is { IsEnum: true } underlying
            ? underlying
            : null;
    }

    /// <summary>Each value's wire name, in declaration order.</summary>
    public static IEnumerable<string> WireValues(Type enumType) =>
        Enum.GetNames(enumType).Select(JsonNamingPolicy.CamelCase.ConvertName);

    private static void Rewrite(HttpRequest request, Dictionary<string, Type> enums)
    {
        var query = new Dictionary<string, StringValues>(StringComparer.OrdinalIgnoreCase);
        foreach (var (key, values) in request.Query)
        {
            query[key] = enums.TryGetValue(key, out var type) ? ToNames(key, values, type) : values;
        }

        request.Query = new QueryCollection(query);
    }

    private static StringValues ToNames(string key, StringValues values, Type type)
    {
        var names = Names.GetOrAdd(type, NamesOf);
        var rewritten = new string?[values.Count];
        for (var i = 0; i < values.Count; i++)
        {
            var value = values[i];
            // An empty value is a missing one; binding decides whether that is allowed.
            if (string.IsNullOrEmpty(value))
            {
                rewritten[i] = value;
            }
            else if (names.TryGetValue(value, out var name))
            {
                rewritten[i] = name;
            }
            else
            {
                throw new BadHttpRequestException($"The query value of '{key}' is not allowed.");
            }
        }

        return new StringValues(rewritten);
    }

    private static Dictionary<string, string> NamesOf(Type type) =>
        Enum.GetNames(type)
            .ToDictionary(
                JsonNamingPolicy.CamelCase.ConvertName,
                name => name,
                StringComparer.OrdinalIgnoreCase
            );

    // The query keys of an endpoint's enum parameters, found as minimal APIs find them: a
    // parameter marked [FromQuery], or one with no source that is not a route value.
    private static Dictionary<string, Type> QueryEnumsOf(Endpoint endpoint)
    {
        var enums = new Dictionary<string, Type>(StringComparer.OrdinalIgnoreCase);
        if (endpoint.Metadata.GetMetadata<MethodInfo>() is not { } handler)
        {
            return enums;
        }

        var route = (endpoint as RouteEndpoint)?.RoutePattern;
        foreach (var parameter in handler.GetParameters())
        {
            if (parameter.IsDefined(typeof(AsParametersAttribute)))
            {
                foreach (var property in parameter.ParameterType.GetProperties())
                {
                    if (property.CanWrite)
                    {
                        Add(property.Name, property.PropertyType, property);
                    }
                }
            }
            else if (parameter.Name is { } name)
            {
                Add(name, parameter.ParameterType, parameter);
            }
        }

        return enums;

        void Add(string name, Type type, ICustomAttributeProvider source)
        {
            if (EnumOf(type) is not { } enumType)
            {
                return;
            }

            var attributes = source.GetCustomAttributes(inherit: true);
            if (attributes.OfType<IFromQueryMetadata>().FirstOrDefault() is { } fromQuery)
            {
                enums[fromQuery.Name ?? name] = enumType;
            }
            else if (
                !attributes.Any(a =>
                    a
                        is IFromRouteMetadata
                            or IFromHeaderMetadata
                            or IFromBodyMetadata
                            or IFromFormMetadata
                            or IFromServiceMetadata
                ) && route?.GetParameter(name) is null
            )
            {
                enums[name] = enumType;
            }
        }
    }
}
