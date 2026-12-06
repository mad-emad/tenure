namespace Tenure.Api.Common.Export;

/// <summary>One exported column: its header and how a row gives its value.</summary>
public sealed record ExportColumn<T>(string Header, Func<T, object?> Value);
