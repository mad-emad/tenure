namespace Tenure.Api.Common.Activity;

/// <summary>One changed field of an audit event; a sensitive field (ACT-05) is stored without values.</summary>
public sealed record FieldChange(string Field, string? From, string? To, bool Sensitive = false);
