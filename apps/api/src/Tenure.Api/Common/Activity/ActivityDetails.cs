namespace Tenure.Api.Common.Activity;

/// <summary>The optional details of an audit event: the changed fields and a note (ACT-01).</summary>
public sealed record ActivityDetails(
    IReadOnlyList<FieldChange>? Changes = null,
    string? Note = null
);
