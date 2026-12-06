using System.Text.Json;

namespace Tenure.Api.Common.Errors;

/// <summary>The wire spelling of enum values and member names (05-architecture.md API-61).</summary>
public static class JsonNaming
{
    /// <summary>An enum value as it travels (camelCase string); other values unchanged.</summary>
    public static object EnumValue(object value) =>
        value is Enum e ? JsonNamingPolicy.CamelCase.ConvertName(e.ToString()) : value;

    public static string Member(string name) => JsonNamingPolicy.CamelCase.ConvertName(name);
}
