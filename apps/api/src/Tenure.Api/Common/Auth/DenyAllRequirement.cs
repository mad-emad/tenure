using Microsoft.AspNetCore.Authorization;

namespace Tenure.Api.Common.Auth;

/// <summary>The fallback policy's requirement: never met (04-security.md AUTHZ-01).</summary>
internal sealed class DenyAllRequirement : IAuthorizationRequirement;
