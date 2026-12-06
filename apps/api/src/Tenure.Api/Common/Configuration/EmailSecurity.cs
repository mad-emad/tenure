namespace Tenure.Api.Common.Configuration;

/// <summary>How the SMTP connection is secured (08-self-hosting.md §3.2).</summary>
public enum EmailSecurity
{
    StartTls,
    SslOnConnect,
    None,
}
