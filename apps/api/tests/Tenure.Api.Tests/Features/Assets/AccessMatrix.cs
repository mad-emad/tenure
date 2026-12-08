using Tenure.Api.Tests.Support;

namespace Tenure.Api.Tests.Features.Assets;

/// <summary>The Assets module's rows of the permission matrix (04-security.md AUTHZ-20).</summary>
public sealed class AssetsAccessMatrix : IAccessMatrix
{
    public IEnumerable<AccessRow> Rows =>
        [
            // Categories and types: Admin only (AST-04).
            new("GET", "/api/v1/asset-categories", AccessWords.Admin),
            new("GET", "/api/v1/asset-categories/options", AccessWords.Admin),
            new("GET", "/api/v1/asset-categories/{id:guid}", AccessWords.Admin),
            new("POST", "/api/v1/asset-categories", AccessWords.Admin),
            new("PUT", "/api/v1/asset-categories/{id:guid}", AccessWords.Admin),
            new("DELETE", "/api/v1/asset-categories/{id:guid}", AccessWords.Admin),
            new("GET", "/api/v1/asset-types", AccessWords.Admin),
            new("GET", "/api/v1/asset-types/options", AccessWords.Admin),
            new("GET", "/api/v1/asset-types/{id:guid}", AccessWords.Admin),
            new("POST", "/api/v1/asset-types", AccessWords.Admin),
            new("PUT", "/api/v1/asset-types/{id:guid}", AccessWords.Admin),
            new("DELETE", "/api/v1/asset-types/{id:guid}", AccessWords.Admin),
            // Asset register, summary, history, photos and transitions: Admin only (AST-04, AST-31).
            new("GET", "/api/v1/assets", AccessWords.Admin),
            new("GET", "/api/v1/assets/summary", AccessWords.Admin),
            new("GET", "/api/v1/assets/employees/{id:guid}/history", AccessWords.Admin),
            new("GET", "/api/v1/assets/{id:guid}", AccessWords.Admin),
            new("POST", "/api/v1/assets", AccessWords.Admin),
            new("PUT", "/api/v1/assets/{id:guid}", AccessWords.Admin),
            new("DELETE", "/api/v1/assets/{id:guid}", AccessWords.Admin),
            new("POST", "/api/v1/assets/bulk-delete", AccessWords.Admin),
            new("POST", "/api/v1/assets/{id:guid}/photos", AccessWords.Admin),
            new("DELETE", "/api/v1/assets/{id:guid}/photos/{photoId:guid}", AccessWords.Admin),
            new("POST", "/api/v1/assets/{id:guid}/assign", AccessWords.Admin),
            new("POST", "/api/v1/assets/{id:guid}/return", AccessWords.Admin),
            new("POST", "/api/v1/assets/{id:guid}/send-to-maintenance", AccessWords.Admin),
            new("POST", "/api/v1/assets/{id:guid}/back-from-maintenance", AccessWords.Admin),
            new("POST", "/api/v1/assets/{id:guid}/mark-lost", AccessWords.Admin),
            new("POST", "/api/v1/assets/{id:guid}/dispose", AccessWords.Admin),
            // Self-service: currently held assets only (AST-40).
            new("GET", "/api/v1/me/assets", AccessWords.Self),
        ];
}
