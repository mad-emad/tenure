import type { AuditChangeItem, ListActivityItem } from "@/lib/api/generated/model";

export function readable(value: string) {
  return value
    .replaceAll(/([a-z])([A-Z])/gu, "$1 $2")
    .replaceAll(/[-.]/gu, " ")
    .toLowerCase();
}

export function describeEvent(
  event: Pick<ListActivityItem, "actorName" | "entityType" | "entityLabel" | "action">,
) {
  const verb = readable(event.action.split(".").at(-1) ?? event.action);
  const target = readable(event.entityType);
  return [
    event.actorName || "System",
    verb,
    target,
    event.entityLabel ? "“" + event.entityLabel + "”" : "",
  ]
    .filter(Boolean)
    .join(" ");
}

export function describeChange(change: AuditChangeItem) {
  const field = readable(change.field);
  if (change.sensitive || (change.from === null && change.to === null)) return field + " changed";
  return field + ": " + (change.from ?? "—") + " → " + (change.to ?? "—");
}
