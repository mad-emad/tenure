using System.Net;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.EntityFrameworkCore;
using Tenure.Api.Features.Attendance.Domain;
using Tenure.Api.Features.Compensation.Domain;
using Tenure.Api.Features.Hiring.Candidates;
using Tenure.Api.Features.Hiring.Offers;
using Tenure.Api.Features.Hiring.Tasks;
using Tenure.Api.Features.People.Domain;
using Tenure.Api.Tests.Support;

namespace Tenure.Api.Tests.Features.Hiring;

internal static class HiringTestData
{
    public static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter(JsonNamingPolicy.CamelCase) },
    };

    public static Task<Guid> DefaultShiftIdAsync(this TestOrganization org, CancellationToken ct) =>
        org.ReadAsync(db => db.Set<Shift>().Select(s => s.Id).FirstAsync(ct));

    public static async Task<CandidateResponse> CreateCandidateAsync(
        HttpClient admin,
        CancellationToken ct,
        string name = "Jordan Alvarez",
        string email = "jordan.alvarez@example.com",
        string jobTitle = "Backend Engineer",
        Guid? departmentId = null,
        string? phone = "+1-555-0199"
    )
    {
        using var response = await admin.PostAsJsonAsync(
            "/api/v1/candidates",
            new CreateCandidate.Request
            {
                Name = name,
                Email = email,
                Phone = phone,
                JobTitle = jobTitle,
                DepartmentId = departmentId,
            },
            ct
        );
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        return (await response.Content.ReadFromJsonAsync<CandidateResponse>(Json, ct))!;
    }

    public static async Task<CandidateTaskResponse> CreateTaskAsync(
        HttpClient admin,
        Guid candidateId,
        DateOnly startsOn,
        DateOnly endsOn,
        CancellationToken ct,
        string name = "Technical interview",
        Guid? feedbackProviderId = null
    )
    {
        using var response = await admin.PostAsJsonAsync(
            $"/api/v1/candidates/{candidateId}/tasks",
            new CreateCandidateTask.Request
            {
                Name = name,
                Description = "Discuss architecture and testing habits.",
                StartsOn = startsOn,
                EndsOn = endsOn,
                FeedbackProviderId = feedbackProviderId,
            },
            ct
        );
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        return (await response.Content.ReadFromJsonAsync<CandidateTaskResponse>(Json, ct))!;
    }

    public static async Task<JobOfferResponse> CreateOfferAsync(
        HttpClient admin,
        Guid candidateId,
        Guid companyId,
        DateOnly joiningDate,
        DateOnly validUntil,
        CancellationToken ct,
        Guid? departmentId = null,
        string jobTitle = "Backend Engineer"
    )
    {
        using var response = await admin.PostAsJsonAsync(
            $"/api/v1/candidates/{candidateId}/offer",
            new JobOfferInput
            {
                JobTitle = jobTitle,
                CompanyId = companyId,
                DepartmentId = departmentId,
                WorkType = WorkType.Permanent,
                TimeType = TimeType.FullTime,
                JoiningDate = joiningDate,
                ValidUntil = validUntil,
            },
            ct
        );
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        return (await response.Content.ReadFromJsonAsync<JobOfferResponse>(Json, ct))!;
    }

    public static async Task SetPayAsync(
        HttpClient compAdmin,
        Guid offerId,
        decimal? basicSalary,
        PaymentMethod method,
        CancellationToken ct
    )
    {
        using var response = await compAdmin.PutAsJsonAsync(
            $"/api/v1/job-offers/{offerId}/pay",
            new UpdateJobOfferPay.Request { BasicSalary = basicSalary, PaymentMethod = method },
            ct
        );
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    public static async Task<JobOfferResponse> ReleaseAndAcceptAsync(
        HttpClient admin,
        Guid offerId,
        CancellationToken ct
    )
    {
        using var released = await admin.PostAsync(
            $"/api/v1/job-offers/{offerId}/release",
            null,
            ct
        );
        Assert.Equal(HttpStatusCode.OK, released.StatusCode);
        using var accepted = await admin.PostAsJsonAsync(
            $"/api/v1/job-offers/{offerId}/respond",
            new RecordJobOfferAnswer.Request { Accepted = true },
            ct
        );
        Assert.Equal(HttpStatusCode.OK, accepted.StatusCode);
        return (await accepted.Content.ReadFromJsonAsync<JobOfferResponse>(Json, ct))!;
    }

    public static HireCandidate.Request HireInput(
        Guid shiftId,
        CandidateResponse candidate,
        JobOfferResponse offer,
        string? email = null,
        Guid? reportingManagerId = null
    ) =>
        new()
        {
            Name = candidate.Name,
            WorkEmail = email ?? candidate.Email,
            CompanyId = offer.Company.Id,
            DepartmentId = offer.Department?.Id,
            ReportingManagerId = reportingManagerId,
            JobTitle = offer.JobTitle,
            JoiningDate = offer.JoiningDate,
            ShiftId = shiftId,
            WorkType = offer.WorkType,
            TimeType = offer.TimeType,
            Phone = candidate.Phone,
        };
}
