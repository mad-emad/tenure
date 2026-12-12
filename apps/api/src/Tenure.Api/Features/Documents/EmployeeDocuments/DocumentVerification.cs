using Tenure.Api.Common.Activity;
using Tenure.Api.Common.Auth;
using Tenure.Api.Common.Contracts;
using Tenure.Api.Common.Notifications;
using Tenure.Api.Common.Time;
using Tenure.Api.Features.Documents.Domain;

namespace Tenure.Api.Features.Documents.EmployeeDocuments;

internal sealed class DocumentVerification(
    Access access,
    OrgClock clock,
    IActivityLog activity,
    INotifier notifier
)
{
    public async Task SubmittedAsync(
        EmployeeDocument document,
        DocumentType type,
        CancellationToken ct
    )
    {
        if (!type.RequiresVerification)
        {
            document.VerifyAutomatically(clock.Now);
            return;
        }
        var recipients = await access.EligibleDecidersAsync(
            DecisionKind.Document,
            document.EmployeeId,
            ct
        );
        if (recipients.Count == 0)
        {
            AutoVerify(document);
            return;
        }
        foreach (var recipient in recipients)
            notifier.Notify(
                recipient,
                NotificationKind.DocumentSubmitted,
                Target(document, type.Name)
            );
    }

    public async Task TryAutoVerifyAsync(
        EmployeeDocument document,
        string typeName,
        CancellationToken ct
    )
    {
        var recipients = await access.EligibleDecidersAsync(
            DecisionKind.Document,
            document.EmployeeId,
            ct
        );
        if (recipients.Count != 0)
            return;
        AutoVerify(document);
        NotifyDecision(document, typeName);
    }

    private void AutoVerify(EmployeeDocument document)
    {
        document.VerifyAutomatically(clock.Now);
        activity.Record(ActivityAction.AutoApproved, document, DocumentsRules.AutoApprovalNote);
    }

    public void NotifyDecision(EmployeeDocument document, string typeName) =>
        notifier.Notify(
            document.EmployeeId,
            NotificationKind.DocumentDecided,
            Target(document, typeName)
        );

    private static NotificationTarget Target(EmployeeDocument document, string typeName) =>
        new(
            nameof(EmployeeDocument),
            document.Id,
            new Dictionary<string, string>(StringComparer.Ordinal)
            {
                ["documentType"] = typeName,
                ["decision"] = document.Status.ToString(),
            }
        );
}
