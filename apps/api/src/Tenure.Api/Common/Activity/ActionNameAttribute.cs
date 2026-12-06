namespace Tenure.Api.Common.Activity;

/// <summary>
/// The exact action name of an <see cref="ActivityAction"/> whose name in the rules chapters is
/// not the <c>&lt;entity&gt;.&lt;verb&gt;</c> derived from the recorded entity's type. The
/// rules chapters' names are authoritative (02-rules/dashboard-and-activity.md ACT-01).
/// </summary>
[AttributeUsage(AttributeTargets.Field)]
public sealed class ActionNameAttribute(string name) : Attribute
{
    public string Name { get; } = name;
}
