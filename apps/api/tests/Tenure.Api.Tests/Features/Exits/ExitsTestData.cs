using System.Net;
using System.Text.Json;
using System.Text.Json.Serialization;
using Tenure.Api.Features.Exits.Requests;

namespace Tenure.Api.Tests.Features.Exits;

internal static class ExitsTestData
{
    public static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter(JsonNamingPolicy.CamelCase) },
    };

    public static async Task<ExitDetailResponse> FileResignationAsync(
        HttpClient employee,
        DateOnly lastWorkingDate,
        CancellationToken ct,
        string reason = "Moving to another city."
    )
    {
        using var response = await employee.PostAsJsonAsync(
            "/api/v1/me/exit",
            new FileResignation.Request { LastWorkingDate = lastWorkingDate, Reason = reason },
            ct
        );
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        return (await response.Content.ReadFromJsonAsync<ExitDetailResponse>(Json, ct))!;
    }

    public static async Task<ExitDetailResponse> FileTerminationAsync(
        HttpClient admin,
        Guid employeeId,
        DateOnly lastWorkingDate,
        CancellationToken ct,
        bool discussed = true,
        string reason = "Role eliminated after restructuring."
    )
    {
        using var response = await admin.PostAsJsonAsync(
            "/api/v1/exits",
            new FileTermination.Request
            {
                EmployeeId = employeeId,
                LastWorkingDate = lastWorkingDate,
                Reason = reason,
                DiscussedWithEmployee = discussed,
            },
            ct
        );
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        return (await response.Content.ReadFromJsonAsync<ExitDetailResponse>(Json, ct))!;
    }
}
