using Microsoft.AspNetCore.Http.HttpResults;
using Tenure.Api.Common.Activity;
using Tenure.Api.Common.Auth;
using Tenure.Api.Common.Contracts;
using Tenure.Api.Common.Persistence;
using Tenure.Api.Features.Identity.Domain;
using Tenure.Api.Features.People.Domain;

namespace Tenure.Api.Features.Identity.Sessions;

/// <summary>
/// <c>DELETE /api/v1/session</c> (04-security.md SEC-10, SEC-12): with a valid session it rotates
/// the security stamp, which ends the person's sessions on every device, and records the sign-out
/// (SEC-81); in every case it deletes the cookie.
/// </summary>
public static class SignOut
{
    public static RouteHandlerBuilder Map(RouteGroupBuilder group) =>
        group.MapDelete("", Handle).WithName(nameof(SignOut)).AllowAnonymous().ToleratesEndedDemo();

    internal static async Task<NoContent> Handle(
        CurrentUser user,
        AppDbContext db,
        SessionIssuer sessions,
        IActivityLog activity,
        CancellationToken ct
    )
    {
        if (user.IsSignedIn)
        {
            var account = await db.RequireAsync<Account>(user.EmployeeId, ct);
            account.RotateSecurityStamp();
            activity.Record(
                ActivityAction.SignedOut,
                await db.RequireAsync<Employee>(user.EmployeeId, ct)
            );
            await db.SaveChangesAsync(ct);
        }

        await sessions.SignOutAsync();
        return TypedResults.NoContent();
    }
}
