namespace Tenure.Api.Common.Export;

// A plain enum: QueryEnums binds `csv` and `xlsx` in any case and the contract lists them
// (API-61, D78). The summary below is the contract's description of the parameter.

/// <summary>The file format of the export (05-architecture.md API-64).</summary>
public enum ExportFormat
{
    Csv,
    Xlsx,
}
