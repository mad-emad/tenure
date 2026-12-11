using Tenure.Api.Common.Contracts;
using Tenure.Api.Common.Endpoints;
using Tenure.Api.Features.Hiring.Candidates;
using Tenure.Api.Features.Hiring.Offers;
using Tenure.Api.Features.Hiring.Tasks;

namespace Tenure.Api.Features.Hiring;

/// <summary>
/// The Hiring module's services and route groups: the only place its routes are composed
/// (05-architecture.md API-05, API-56).
/// </summary>
public sealed class HiringEndpoints : IEndpointGroup
{
    private const string Tag = "hiring";

    public void AddServices(IServiceCollection services)
    {
        services.AddScoped<IDemoSeed, HiringDemoSeed>();
        services.AddScoped<IFileReadRule, JobOfferDocumentFileReadRule>();
    }

    public void Map(IEndpointRouteBuilder app)
    {
        var candidates = app.MapApiGroup("candidates", Tag);
        ListCandidates.Map(candidates);
        GetCandidate.Map(candidates);
        CreateCandidate.Map(candidates);
        UpdateCandidate.Map(candidates);
        DeleteCandidate.Map(candidates);
        HireCandidate.Map(candidates);
        CreateCandidateTask.Map(candidates);
        UpdateCandidateTask.Map(candidates);
        DeleteCandidateTask.Map(candidates);
        RecordCandidateTaskFeedback.Map(candidates);
        CreateJobOffer.Map(candidates);

        var offers = app.MapApiGroup("job-offers", Tag);
        GetJobOffer.Map(offers);
        UpdateJobOffer.Map(offers);
        DeleteJobOffer.Map(offers);
        GetJobOfferPay.Map(offers);
        UpdateJobOfferPay.Map(offers);
        ReleaseJobOffer.Map(offers);
        RecordJobOfferAnswer.Map(offers);
        AddJobOfferDocument.Map(offers);
        DeleteJobOfferDocument.Map(offers);

        var feedback = app.MapApiGroup("me/feedback-requests", Tag);
        ListMyFeedbackRequests.Map(feedback);
    }
}
