using Tenure.Api.Common.Activity;

namespace Tenure.Api.Common.Contracts;

/// <summary>
/// Adds an audit event to the current unit of work; never saves (05-architecture.md API-13). The
/// actor and instant come from the session and the clock. The details are an
/// <see cref="ActivityDetails"/> or a note. The label is what the trail shows and searches
/// (ACT-07); without one it is the entity's name, title or number.
/// </summary>
public interface IActivityLog
{
    public void Record(
        ActivityAction action,
        object entity,
        object? details = null,
        string? label = null
    );
}
