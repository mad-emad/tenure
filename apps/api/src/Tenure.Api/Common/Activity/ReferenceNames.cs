using Microsoft.EntityFrameworkCore;
using Tenure.Api.Common.Persistence;
using Tenure.Api.Features.Organization.Domain;
using Tenure.Api.Features.People.Domain;

namespace Tenure.Api.Common.Activity;

/// <summary>
/// Puts the names of companies, departments and people in place of their ids in an event's
/// changes, so a history reads "department: Sales → Engineering" and stays readable after a rename
/// or a deletion (02-rules/dashboard-and-activity.md ACT-01, ACT-08).
/// </summary>
public static class ReferenceNames
{
    private static readonly Dictionary<string, string> Fields = new(StringComparer.Ordinal)
    {
        ["companyId"] = "company",
        ["departmentId"] = "department",
        ["reportingManagerId"] = "reportingManager",
    };

    public static async Task<IReadOnlyList<FieldChange>> NamedAsync(
        AppDbContext db,
        IReadOnlyList<FieldChange> changes,
        CancellationToken ct
    )
    {
        var ids = changes
            .Where(c => Fields.ContainsKey(c.Field))
            .SelectMany(c => new[] { c.From, c.To })
            .Select(value => Guid.TryParse(value, out var id) ? id : (Guid?)null)
            .OfType<Guid>()
            .Distinct()
            .ToList();
        if (ids.Count == 0)
        {
            return changes;
        }

        var names = await db.Set<Company>()
            .Where(c => ids.Contains(c.Id))
            .Select(c => new { c.Id, c.Name })
            .Concat(
                db.Set<Department>()
                    .Where(d => ids.Contains(d.Id))
                    .Select(d => new { d.Id, d.Name })
            )
            .Concat(
                db.Set<Employee>().Where(e => ids.Contains(e.Id)).Select(e => new { e.Id, e.Name })
            )
            .ToDictionaryAsync(x => x.Id, x => x.Name, ct);
        string? Name(string? value) =>
            Guid.TryParse(value, out var id) && names.TryGetValue(id, out var name) ? name : value;
        return
        [
            .. changes.Select(c =>
                Fields.TryGetValue(c.Field, out var field)
                    ? c with
                    {
                        Field = field,
                        From = Name(c.From),
                        To = Name(c.To),
                    }
                    : c
            ),
        ];
    }
}
