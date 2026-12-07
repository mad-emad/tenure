namespace Tenure.Api.Common.Auth;

/// <summary>
/// What the deciders of a request see about its requester, one rule for every request kind so
/// each module's responses carry it the same way.
/// </summary>
public static class RequestNotes
{
    /// <summary>
    /// The requester's end date while the request waits, for "Employment ends on &lt;date&gt;"
    /// (02-rules/people.md PPL-83): ending employment leaves Waiting requests alone, and the people
    /// who may still decide them need to know. The requester is not shown it on their own request.
    /// </summary>
    public static DateOnly? EmploymentEndsOn(
        Access access,
        Guid requesterId,
        bool isWaiting,
        DateOnly? endDate
    ) => isWaiting && !access.IsSelf(requesterId) ? endDate : null;
}
