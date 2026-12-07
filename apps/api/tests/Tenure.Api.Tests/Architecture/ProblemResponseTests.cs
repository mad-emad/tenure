using System.Text.Json;
using Tenure.Api.Tests.Support;

namespace Tenure.Api.Tests.Architecture;

/// <summary>
/// Every failure in the contract is a problem body (05-architecture.md §3.5), so the generated
/// client types each hook's error (WEB-17). The rule runs over the committed document and over a
/// deliberately broken one, to show that it fails when it should.
/// </summary>
[Trait("Kind", "Unit")]
public sealed class ProblemResponseTests
{
    private const string ProblemRef = "#/components/schemas/ProblemDetails";

    private static readonly JsonElement Contract = JsonElement.Parse(
        File.ReadAllText(Path.Combine(RepositoryPaths.Root, "contracts", "openapi.json"))
    );

    [Fact]
    [Trait("Req", "API-17")]
    public void Every_error_status_of_every_operation_carries_the_problem_body()
    {
        Assert.Empty(Violations(Contract));
    }

    [Fact]
    [Trait("Req", "API-17")]
    public void The_problem_schema_carries_the_members_of_section_3_5()
    {
        var schema = Contract
            .GetProperty("components")
            .GetProperty("schemas")
            .GetProperty("ProblemDetails");
        var required = schema.GetProperty("required").EnumerateArray().Select(v => v.GetString());
        var members = schema.GetProperty("properties").EnumerateObject().Select(p => p.Name);

        Assert.Equal(
            ["type", "title", "status", "code", "traceId"],
            required,
            StringComparer.Ordinal
        );
        Assert.Equal(
            [
                "type",
                "title",
                "status",
                "detail",
                "code",
                "traceId",
                "errors",
                "field",
                "references",
                "currentStatus",
            ],
            members,
            StringComparer.Ordinal
        );
    }

    // The failures column of the Departments table in 05-architecture.md §4, plus what every
    // endpoint of its shape can answer: 401 without a session, 413 for a body over its limit,
    // 415 for a body of another type, 500 for anything unexpected.
    [Theory]
    [Trait("Req", "API-17")]
    [InlineData("ListDepartments", "400,401,500")]
    [InlineData("ListDepartmentOptions", "401,500")]
    [InlineData("GetDepartment", "401,404,500")]
    [InlineData("CreateDepartment", "400,401,403,409,413,415,500")]
    [InlineData("UpdateDepartment", "400,401,403,404,409,413,415,500")]
    [InlineData("DeleteDepartment", "401,403,404,409,500")]
    public void The_departments_operations_list_the_failures_of_the_reference_slice(
        string operationId,
        string statuses
    )
    {
        var operation = Operations(Contract)
            .Single(o => string.Equals(o.Id, operationId, StringComparison.Ordinal));

        Assert.Equal(statuses, string.Join(",", ErrorStatuses(operation.Value)));
    }

    [Fact]
    [Trait("Req", "API-17")]
    [Trait("Req", "SEC-44")]
    public void Exactly_the_operations_that_read_a_body_list_413()
    {
        var mismatched = Operations(Contract)
            .Where(o =>
                o.Value.TryGetProperty("requestBody", out _)
                != ErrorStatuses(o.Value).Contains("413", StringComparer.Ordinal)
            )
            .Select(o => o.Id);

        Assert.Contains(Operations(Contract), o =>
            string.Equals(o.Id, "SignIn", StringComparison.Ordinal)
            && ErrorStatuses(o.Value).Contains("413", StringComparer.Ordinal)
        );
        Assert.Empty(mismatched);
    }

    [Fact]
    [Trait("Req", "API-17")]
    public void A_broken_document_is_caught()
    {
        var broken = JsonElement.Parse(
            """
            {
              "paths": {
                "/api/v1/broken": {
                  "get": {
                    "operationId": "Bare",
                    "responses": {
                      "200": { "description": "OK" },
                      "404": { "description": "Not Found" },
                      "500": { "description": "Internal Server Error", "content": { "application/problem+json": { "schema": { "$ref": "#/components/schemas/ProblemDetails" } } } }
                    }
                  },
                  "post": {
                    "operationId": "WrongBody",
                    "responses": {
                      "201": { "description": "Created" },
                      "409": { "description": "Conflict", "content": { "application/json": { "schema": { "$ref": "#/components/schemas/ProblemDetails" } } } },
                      "422": { "description": "Unprocessable Entity", "content": { "application/problem+json": { "schema": { "type": "object" } } } }
                    }
                  }
                }
              }
            }
            """
        );

        Assert.Equal(
            [
                "Bare 404: no application/problem+json body",
                "WrongBody 409: no application/problem+json body",
                "WrongBody 422: the body is not " + ProblemRef,
                "WrongBody: no 500",
            ],
            Violations(broken),
            StringComparer.Ordinal
        );
    }

    /// <summary>Each error response without the shared problem body, and each operation without a 500.</summary>
    private static List<string> Violations(JsonElement document)
    {
        var violations = new List<string>();
        foreach (var (id, operation) in Operations(document))
        {
            var responses = operation.GetProperty("responses");
            foreach (var response in responses.EnumerateObject().Where(r => IsError(r.Name)))
            {
                if (
                    !response.Value.TryGetProperty("content", out var content)
                    || !content.TryGetProperty("application/problem+json", out var media)
                    || content.EnumerateObject().Count() != 1
                )
                {
                    violations.Add($"{id} {response.Name}: no application/problem+json body");
                }
                else if (
                    !media.TryGetProperty("schema", out var schema)
                    || !schema.TryGetProperty("$ref", out var reference)
                    || !string.Equals(reference.GetString(), ProblemRef, StringComparison.Ordinal)
                )
                {
                    violations.Add($"{id} {response.Name}: the body is not {ProblemRef}");
                }
            }

            if (!responses.TryGetProperty("500", out _))
            {
                violations.Add($"{id}: no 500");
            }
        }

        return violations;
    }

    private static IEnumerable<(string Id, JsonElement Value)> Operations(JsonElement document) =>
        document
            .GetProperty("paths")
            .EnumerateObject()
            .SelectMany(path => path.Value.EnumerateObject())
            .Where(o => o.Value.TryGetProperty("responses", out _))
            .Select(o => (o.Value.GetProperty("operationId").GetString() ?? "", o.Value));

    private static IEnumerable<string> ErrorStatuses(JsonElement operation) =>
        operation.GetProperty("responses").EnumerateObject().Select(r => r.Name).Where(IsError);

    private static bool IsError(string status) => status.Length == 3 && status[0] is '4' or '5';
}
