namespace Tenure.Api.Common.Errors;

/// <summary>One kind of record that still refers to the one being deleted (X-32).</summary>
public sealed record EntityReference(string EntityType, int Count);
