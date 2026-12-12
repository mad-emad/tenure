import type { Route } from "next";
import { type NotificationItem, NotificationKind } from "@/lib/api/generated/model";
import { type NotificationKind as RouteNotificationKind, notificationHref } from "@/lib/routes";

// Exhaustive map from the generated camelCase API enum to the interim PascalCase enum in
// `lib/routes.ts` (NTF-03, WP-02 gap G-02). A new API kind fails the type check here.
const toRouteKind: Record<NotificationKind, RouteNotificationKind> = {
  [NotificationKind.leaveSubmitted]: "LeaveSubmitted",
  [NotificationKind.leaveDecided]: "LeaveDecided",
  [NotificationKind.leaveCancelled]: "LeaveCancelled",
  [NotificationKind.correctionSubmitted]: "CorrectionSubmitted",
  [NotificationKind.correctionDecided]: "CorrectionDecided",
  [NotificationKind.shiftAssigned]: "ShiftAssigned",
  [NotificationKind.expenseSubmitted]: "ExpenseSubmitted",
  [NotificationKind.expenseDecided]: "ExpenseDecided",
  [NotificationKind.expensePaid]: "ExpensePaid",
  [NotificationKind.loanSubmitted]: "LoanSubmitted",
  [NotificationKind.loanDecided]: "LoanDecided",
  [NotificationKind.loanPaidOut]: "LoanPaidOut",
  [NotificationKind.documentSubmitted]: "DocumentSubmitted",
  [NotificationKind.documentDecided]: "DocumentDecided",
  [NotificationKind.assetAssigned]: "AssetAssigned",
  [NotificationKind.exitSubmitted]: "ExitSubmitted",
  [NotificationKind.exitDecided]: "ExitDecided",
  [NotificationKind.candidateTaskAssigned]: "CandidateTaskAssigned",
  [NotificationKind.announcementPosted]: "AnnouncementPosted",
  [NotificationKind.mentionedInAnnouncement]: "MentionedInAnnouncement",
  [NotificationKind.mentionedInComment]: "MentionedInComment",
  [NotificationKind.praiseReceived]: "PraiseReceived",
};

const badgeLabels: Record<string, string> = {
  TopPerformer: "Top Performer",
  LeadershipImpact: "Leadership Impact",
  CustomerHero: "Customer Hero",
  AboveAndBeyond: "Above & Beyond",
  HighFive: "High Five",
  LeavingALegacy: "Leaving a Legacy",
  TeamPlayer: "Team Player",
  RockstarRookie: "Rockstar Rookie",
  RisingStar: "Rising Star",
};

// oxlint-disable-next-line typescript/no-unsafe-type-assertion -- Next typed routes cannot see a runtime #comment fragment
const withFragment = (base: Route, fragment: string): Route => `${base}#${fragment}` as Route;

/** The canonical page a notification opens, with `#comment-<id>` for comment mentions (NTF-02, NTF-03). */
export function notificationTargetHref(item: NotificationItem, selfEmployeeId: string): Route {
  const exitValue = item.displayValues["exitKind"] ?? item.displayValues["kind"];
  const exitKind =
    exitValue === "resignation" || exitValue === "termination" ? exitValue : "resignation";
  const base = notificationHref({
    kind: toRouteKind[item.type],
    entityType: item.entityType,
    entityId: item.entityId,
    selfEmployeeId,
    exitKind,
  });
  const commentId = item.displayValues["commentId"];
  if (
    commentId &&
    (item.type === NotificationKind.mentionedInAnnouncement ||
      item.type === NotificationKind.mentionedInComment)
  ) {
    return withFragment(base, `comment-${commentId}`);
  }
  return base;
}

/** Formats the unread badge count, capped at "99+" (NTF-24). */
export function formatUnreadCount(count: number): string {
  return count > 99 ? "99+" : String(count);
}

function decisionWord(values: Record<string, string>, fallback = "decided"): string {
  const raw = values["decision"]?.trim().toLowerCase();
  if (raw === "approved" || raw === "rejected" || raw === "verified") {
    return raw;
  }
  return fallback;
}

function quoted(value: string | undefined): string {
  return value ? ` "${value}"` : "";
}

/** Human-readable notification sentence built from the type, current actor name, and display values (NTF-04). */
export function notificationMessage(item: NotificationItem): string {
  const actor = item.actorName ?? "System";
  const v = item.displayValues;
  return messages[item.type](actor, v);
}

const messages: Record<
  NotificationKind,
  (actor: string, v: NotificationItem["displayValues"]) => string
> = {
  [NotificationKind.leaveSubmitted]: (actor, v) => {
    return v["startDate"] && v["endDate"]
      ? `${actor} requested leave (${v["startDate"]} to ${v["endDate"]}).`
      : `${actor} submitted a leave request.`;
  },
  [NotificationKind.leaveDecided]: (actor, v) => {
    return `${actor} ${decisionWord(v)} your leave request.`;
  },
  [NotificationKind.leaveCancelled]: (actor) => {
    return `${actor} cancelled your leave request.`;
  },
  [NotificationKind.correctionSubmitted]: (actor, v) => {
    return v["date"]
      ? `${actor} requested an attendance correction for ${v["date"]}.`
      : `${actor} submitted an attendance correction.`;
  },
  [NotificationKind.correctionDecided]: (actor, v) => {
    return v["date"]
      ? `${actor} ${decisionWord(v)} your attendance correction for ${v["date"]}.`
      : `${actor} ${decisionWord(v)} your attendance correction.`;
  },
  [NotificationKind.shiftAssigned]: (actor, v) => {
    return v["shift"]
      ? `${actor} assigned you to the ${v["shift"]} shift.`
      : `${actor} updated your shift assignment.`;
  },
  [NotificationKind.expenseSubmitted]: (actor, v) => {
    return `${actor} submitted expense request${quoted(v["title"])}.`;
  },
  [NotificationKind.expenseDecided]: (actor, v) => {
    return `${actor} ${decisionWord(v)} your expense request${quoted(v["title"])}.`;
  },
  [NotificationKind.expensePaid]: (actor, v) => {
    return `${actor} marked your expense request${quoted(v["title"])} as paid.`;
  },
  [NotificationKind.loanSubmitted]: (actor) => {
    return `${actor} submitted a loan request.`;
  },
  [NotificationKind.loanDecided]: (actor, v) => {
    return `${actor} ${decisionWord(v)} your loan request.`;
  },
  [NotificationKind.loanPaidOut]: (actor) => {
    return `${actor} marked your loan as paid out.`;
  },
  [NotificationKind.documentSubmitted]: (actor, v) => {
    return `${actor} uploaded${quoted(v["documentType"])} for verification.`;
  },
  [NotificationKind.documentDecided]: (actor, v) => {
    return `${actor} ${decisionWord(v, "reviewed")} your document${quoted(v["documentType"])}.`;
  },
  [NotificationKind.assetAssigned]: (actor, v) => {
    return `${actor} assigned an asset${quoted(v["name"] ?? v["tag"])} to you.`;
  },
  [NotificationKind.exitSubmitted]: (actor) => {
    return `${actor} filed an exit request.`;
  },
  [NotificationKind.exitDecided]: (actor, v) => {
    return `${actor} ${decisionWord(v)} your exit request.`;
  },
  [NotificationKind.candidateTaskAssigned]: (actor, v) => {
    return v["taskName"]
      ? `${actor} assigned you feedback task "${v["taskName"]}"${v["candidateName"] ? ` for ${v["candidateName"]}` : ""}.`
      : `${actor} assigned you a candidate feedback task.`;
  },
  [NotificationKind.announcementPosted]: (actor, v) => {
    return `${actor} posted an announcement:${quoted(v["title"]) || " new update"}.`;
  },
  [NotificationKind.mentionedInAnnouncement]: (actor, v) => {
    return `${actor} mentioned you in${quoted(v["title"]) || " an announcement"}.`;
  },
  [NotificationKind.mentionedInComment]: (actor) => {
    return `${actor} mentioned you in a comment.`;
  },
  [NotificationKind.praiseReceived]: (actor, v) => {
    const badge = v["badge"] ? (badgeLabels[v["badge"]] ?? v["badge"]) : null;
    return badge ? `${actor} praised you with ${badge}.` : `${actor} gave you praise.`;
  },
};
