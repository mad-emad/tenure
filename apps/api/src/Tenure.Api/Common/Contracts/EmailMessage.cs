namespace Tenure.Api.Common.Contracts;

/// <summary>One email with a plain-text and an HTML body, both built on the server (HOST-71).</summary>
public sealed record EmailMessage(string To, string Subject, string TextBody, string HtmlBody);
