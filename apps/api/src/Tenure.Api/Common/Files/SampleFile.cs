namespace Tenure.Api.Common.Files;

/// <summary>A built-in sample file (04-security.md SEC-53, 08-self-hosting.md HOST-66).</summary>
public sealed record SampleFile(string Key, string Name, string ContentType, long SizeBytes);
