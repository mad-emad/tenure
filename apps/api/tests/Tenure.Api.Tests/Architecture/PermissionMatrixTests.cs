using System.Net;
using System.Text;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Http.Metadata;
using Microsoft.AspNetCore.Routing;
using Tenure.Api.Tests.Support;

namespace Tenure.Api.Tests.Architecture;

/// <summary>
/// Every endpoint answers each of the five callers as its module's matrix says
/// (04-security.md AUTHZ-18 to AUTHZ-20, 07-testing.md TEST-27), and no endpoint lacks an entry.
/// A body goes in the form the endpoint accepts, so the answer comes from its own policy and
/// handler, never from the framework's 415 endpoint.
/// </summary>
[Trait("Kind", "Integration")]
public sealed partial class PermissionMatrixTests(TestHost host)
{
    private enum Caller
    {
        Anonymous,
        Employee,
        Manager,
        Admin,
        Compensation,
    }

    private const string FormContentType = "multipart/form-data";

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    // The endpoints that read a form (an upload), by "METHOD /route" as the matrix rows print.
    private static readonly IReadOnlySet<string> FormEndpoints = EndpointCatalog
        .All.Where(e =>
            e.Endpoint.Metadata.GetOrderedMetadata<IAcceptsMetadata>()
                .Any(a =>
                    a.ContentTypes.Contains(FormContentType, StringComparer.OrdinalIgnoreCase)
                )
        )
        .Select(e => e.ToString())
        .ToHashSet(StringComparer.Ordinal);

    [Fact]
    [Trait("Req", "AUTHZ-20")]
    public void Every_endpoint_has_exactly_one_matrix_entry()
    {
        var endpoints = EndpointCatalog
            .All.Where(e => e.Route.StartsWith("/api/v1/", StringComparison.Ordinal))
            .Where(e =>
                e.Endpoint.Metadata.GetMetadata<IExcludeFromDescriptionMetadata>()
                    is not { ExcludeFromDescription: true }
            )
            .Select(e => e.ToString())
            .ToHashSet(StringComparer.Ordinal);
        var rows = AccessMatrices.All.Select(r => r.ToString()).ToList();

        Assert.Empty(endpoints.Except(rows, StringComparer.Ordinal));
        Assert.Empty(rows.Except(endpoints, StringComparer.Ordinal));
        Assert.Equal(rows.Count, rows.Distinct(StringComparer.Ordinal).Count());
    }

    [Fact]
    [Trait("Req", "AUTHZ-20")]
    public async Task Every_caller_is_allowed_or_refused_as_the_matrix_says()
    {
        var organization = await TestOrganization.CreateAsync(await host.ApiAsync(), Ct);
        var manager = await organization.AddPersonAsync(Ct, "Morgan Manager");
        var report = await organization.AddPersonAsync(Ct, "Riley Report", manager: manager);
        var people = new Dictionary<Caller, TestPerson>
        {
            [Caller.Employee] = await organization.AddPersonAsync(Ct, "Sam Staff"),
            [Caller.Manager] = manager,
            [Caller.Admin] = await organization.AddPersonAsync(Ct, "Avery Admin", admin: true),
            [Caller.Compensation] = organization.Admin,
        };
        await using var clients = new Clients(organization, people);
        var failures = new List<string>();

        foreach (var row in AccessMatrices.All)
        {
            foreach (var caller in Enum.GetValues<Caller>())
            {
                // Every caller acts on the report's record; a manager is the report's manager.
                var status = await clients.SendAsync(caller, row, report.Id);
                failures.AddRange(Check(row, caller, status, Allows(row, caller)));
                if (
                    row.Path is not null
                    && row.Allowed.HasFlag(AccessWords.Self)
                    && caller != Caller.Anonymous
                )
                {
                    var own = await clients.SendAsync(caller, row, people[caller].Id);
                    failures.AddRange(Check(row, caller, own, allowed: true, " on own record"));
                }
            }
        }

        Assert.Empty(failures);
    }

    private static bool Allows(AccessRow row, Caller caller)
    {
        var words = row.Allowed;
        if (row.Path is null && words.HasFlag(AccessWords.Self))
        {
            // No person in the route: the endpoint concerns the caller.
            words |= AccessWords.Any;
        }

        return caller switch
        {
            _ when words.HasFlag(AccessWords.Anonymous) => true,
            Caller.Anonymous => false,
            _ when words.HasFlag(AccessWords.Any) => true,
            Caller.Manager => words.HasFlag(AccessWords.Manager),
            Caller.Admin => words.HasFlag(AccessWords.Admin),
            Caller.Compensation => (words & (AccessWords.Admin | AccessWords.Compensation))
                != AccessWords.None,
            _ => false,
        };
    }

    private static IEnumerable<string> Check(
        AccessRow row,
        Caller caller,
        HttpStatusCode status,
        bool allowed,
        string note = ""
    )
    {
        var refusal =
            caller == Caller.Anonymous ? HttpStatusCode.Unauthorized : HttpStatusCode.Forbidden;
        var passes = allowed
            ? status is not (HttpStatusCode.Unauthorized or HttpStatusCode.Forbidden)
            : status == refusal;
        if (!passes)
        {
            yield return $"{row} as {caller}{note}: {(int)status}, expected {(allowed ? "allowed" : (int)refusal)}";
        }
    }

    private static string Fill(string route) =>
        RouteParameter()
            .Replace(route, match =>
                match.Groups["constraint"].Value switch
                {
                    "guid" => Guid.NewGuid().ToString(),
                    "int" or "long" => "1",
                    _ => "x",
                }
            );

    [GeneratedRegex(
        @"\{(?<name>[^}:?]+)(:(?<constraint>[^}?]+))?\??\}",
        RegexOptions.ExplicitCapture,
        matchTimeoutMilliseconds: 1000
    )]
    private static partial Regex RouteParameter();

    // One signed-in client per caller, signed in again after a call that changed its cookie
    // (signing out, changing the password).
    private sealed class Clients(
        TestOrganization organization,
        Dictionary<Caller, TestPerson> people
    ) : IAsyncDisposable
    {
        private readonly Dictionary<Caller, HttpClient> _clients = [];

        public async Task<HttpStatusCode> SendAsync(Caller caller, AccessRow row, Guid personId)
        {
            if (!_clients.TryGetValue(caller, out var client))
            {
                client =
                    caller == Caller.Anonymous
                        ? AuthedClient.Anonymous(organization.Api)
                        : await AuthedClient.ForAsync(people[caller], Ct);
                _clients[caller] = client;
            }

            using var request = new HttpRequestMessage(
                new HttpMethod(row.Method),
                row.Path?.Invoke(personId) ?? Fill(row.Route)
            );
            if (row.Method is "POST" or "PUT" or "PATCH")
            {
                request.Content = FormEndpoints.Contains(row.ToString())
                    ? SmallForm()
                    : new StringContent("{}", Encoding.UTF8, "application/json");
            }

            using var response = await client.SendAsync(request, Ct);
            if (response.Headers.Contains("Set-Cookie") && caller != Caller.Anonymous)
            {
                client.Dispose();
                _clients.Remove(caller);
            }

            return response.StatusCode;
        }

        // One small file in the field every upload names "file"; the handler may refuse its
        // content, which is not a refusal of the caller.
        private static MultipartFormDataContent SmallForm()
        {
            var file = new ByteArrayContent("probe"u8.ToArray());
            file.Headers.ContentType = new("application/octet-stream");
            return new MultipartFormDataContent { { file, "file", "probe.bin" } };
        }

        public ValueTask DisposeAsync()
        {
            foreach (var client in _clients.Values)
            {
                client.Dispose();
            }

            return ValueTask.CompletedTask;
        }
    }
}
