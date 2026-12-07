using Microsoft.AspNetCore.Http.HttpResults;
using Tenure.Api.Common.Errors;

namespace Tenure.Api.Features.People;

/// <summary>
/// A JSON body sent to a multipart upload route matches no endpoint, so routing hands it to the
/// framework's 415 endpoint, which has no policy and is refused by the deny-all fallback with 403
/// instead of 415. Each People upload route therefore has a hidden JSON twin under the same policy
/// that answers 415 <c>common.unsupported_media_type</c>. Interim: removed once the platform
/// answers 415 itself (integrator request in the WP-11 report).
/// </summary>
public static class UploadRefusals
{
    public static void MapJsonRefusal(
        this RouteGroupBuilder group,
        string method,
        string pattern,
        string policy
    ) =>
        group
            .MapMethods(pattern, [method], Refuse)
            .Accepts(typeof(object), "application/json")
            .ExcludeFromDescription()
            .RequireAuthorization(policy);

    private static ProblemHttpResult Refuse() =>
        TypedResults.Problem(ProblemWriter.Create(CommonErrors.UnsupportedMediaType));
}
