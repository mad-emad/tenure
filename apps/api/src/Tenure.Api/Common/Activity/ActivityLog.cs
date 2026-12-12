using System.Collections.Frozen;
using System.Reflection;
using System.Text;
using System.Text.Json;
using Tenure.Api.Common.Auth;
using Tenure.Api.Common.Contracts;
using Tenure.Api.Common.Persistence;

namespace Tenure.Api.Common.Activity;

/// <summary>
/// Adds an audit event to the current unit of work; the caller saves it with the change it
/// describes (05-architecture.md API-13, 02-rules/dashboard-and-activity.md ACT-02). The actor and
/// the instant come from the session and the clock, never from the request (SEC-82).
/// </summary>
public sealed class ActivityLog(AppDbContext db, CurrentUser user, TimeProvider clock)
    : IActivityLog
{
    private static readonly string[] LabelProperties =
    [
        "Name",
        "Title",
        "EmployeeNumber",
        "Number",
    ];

    // The members that carry their rules chapter's name (ActionNameAttribute).
    private static readonly FrozenDictionary<ActivityAction, string> ExplicitNames =
        typeof(ActivityAction)
            .GetFields(BindingFlags.Public | BindingFlags.Static)
            .Select(field =>
                (
                    Action: (ActivityAction)field.GetValue(null)!,
                    field.GetCustomAttribute<ActionNameAttribute>()?.Name
                )
            )
            .Where(entry => entry.Name is not null)
            .ToFrozenDictionary(entry => entry.Action, entry => entry.Name!);

    public void Record(
        ActivityAction action,
        object entity,
        object? details = null,
        string? label = null
    )
    {
        var type = entity.GetType();
        var id =
            type.GetProperty("Id")?.GetValue(entity) as Guid?
            ?? throw new ArgumentException($"{type.Name} has no Guid Id.", nameof(entity));
        // An entity without a name, title or number (praise, a comment) passes its own label,
        // so the trail can show and search it (ACT-07).
        var shown = string.IsNullOrEmpty(label) ? LabelOf(entity, type) : label;

        var info = details switch
        {
            ActivityDetails d => d,
            string note => new ActivityDetails(Note: note),
            null => new ActivityDetails(),
            _ => throw new ArgumentException(
                "Details are ActivityDetails or a note.",
                nameof(details)
            ),
        };

        db.Add(
            new AuditEvent(
                clock.GetUtcNow(),
                user.ActorId,
                user.ActorName,
                ActionCode(type.Name, action),
                type.Name,
                id,
                shown ?? "",
                info.Changes is { Count: > 0 } changes ? Serialize(changes) : null,
                info.Note ?? ""
            )
        );
    }

    private static string? LabelOf(object entity, Type type) =>
        LabelProperties
            .Select(name =>
                type.GetProperty(name, BindingFlags.Public | BindingFlags.Instance)
                    ?.GetValue(entity)
            )
            .OfType<string>()
            .FirstOrDefault(value => value.Length > 0);

    /// <summary>
    /// The member's explicit name, or <c>&lt;entity&gt;.&lt;verb&gt;</c> in lower-case kebab
    /// form (ACT-01).
    /// </summary>
    public static string ActionCode(string entityType, ActivityAction action) =>
        ExplicitNames.TryGetValue(action, out var name)
            ? name
            : $"{Kebab(entityType)}.{Kebab(action.ToString())}";

    private static string Kebab(string pascal)
    {
        var builder = new StringBuilder(pascal.Length + 4);
        for (var i = 0; i < pascal.Length; i++)
        {
            if (char.IsUpper(pascal[i]) && i > 0)
            {
                builder.Append('-');
            }

            builder.Append(char.ToLowerInvariant(pascal[i]));
        }

        return builder.ToString();
    }

    // Sensitive fields keep their name and lose their values (ACT-05, DM-105).
    private static string Serialize(IReadOnlyList<FieldChange> changes) =>
        JsonSerializer.Serialize(
            changes.Select(c =>
                c.Sensitive
                    ? (object)new { field = c.Field }
                    : new
                    {
                        field = c.Field,
                        from = c.From,
                        to = c.To,
                    }
            )
        );
}
