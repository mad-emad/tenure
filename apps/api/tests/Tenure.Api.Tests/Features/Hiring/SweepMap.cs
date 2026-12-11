using Tenure.Api.Common.Files;
using Tenure.Api.Features.Hiring.Domain;
using Tenure.Api.Features.People.Domain;
using Tenure.Api.Tests.Support;

namespace Tenure.Api.Tests.Features.Hiring;

/// <summary>The Hiring module's part of the sweep type map (04-security.md ISO-18 step 8).</summary>
public sealed class HiringSweepMap : ISweepMap
{
    public IReadOnlyDictionary<string, Type> Routes { get; } =
        new Dictionary<string, Type>(StringComparer.Ordinal)
        {
            ["/api/v1/candidates"] = typeof(Candidate),
            ["/api/v1/candidates/{id}/tasks"] = typeof(CandidateTask),
            ["/api/v1/job-offers"] = typeof(JobOffer),
            ["/api/v1/job-offers/{id}/documents"] = typeof(StoredFile),
        };

    public IReadOnlyDictionary<string, Type> Members { get; } =
        new Dictionary<string, Type>(StringComparer.Ordinal)
        {
            ["feedbackProviderId"] = typeof(Employee),
        };
}
