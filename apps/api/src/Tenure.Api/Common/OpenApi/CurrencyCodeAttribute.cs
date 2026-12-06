namespace Tenure.Api.Common.OpenApi;

/// <summary>
/// Publishes the server's currency list (<c>Currencies.Allowed</c>) as the member's <c>enum</c> in
/// the OpenAPI document, so the generated client carries the list the setup form offers
/// (08-self-hosting.md §6.2) and no public endpoint has to return it (04-security.md SEC-34). It
/// documents only: the request still checks the code itself.
/// </summary>
[AttributeUsage(AttributeTargets.Property)]
public sealed class CurrencyCodeAttribute : Attribute;
