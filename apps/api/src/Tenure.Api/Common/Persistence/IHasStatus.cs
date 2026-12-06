namespace Tenure.Api.Common.Persistence;

/// <summary>
/// An entity with a <c>Status</c> property. The convention makes that property a concurrency
/// token, so every decision is a conditional update on the expected status and the second of
/// two simultaneous decisions answers 409 <c>common.state_changed</c> (05-architecture.md
/// API-30).
/// </summary>
public interface IHasStatus
{
    public const string PropertyName = "Status";
}
