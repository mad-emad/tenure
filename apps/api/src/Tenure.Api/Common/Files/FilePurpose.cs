namespace Tenure.Api.Common.Files;

/// <summary>Which types a field accepts (04-security.md SEC-54).</summary>
public enum FilePurpose
{
    /// <summary>JPEG, PNG or WebP.</summary>
    Picture,

    /// <summary>Pictures and PDF: documents, receipts and other attachments.</summary>
    Document,
}
