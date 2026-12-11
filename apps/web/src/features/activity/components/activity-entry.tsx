import { DateText } from "@/components/shared/format";
import type { ListActivityItem } from "@/lib/api/generated/model";
import { describeEvent, describeChange } from "../format";
export function ActivityEntry({ event }: { event: ListActivityItem }) {
  return (
    <div className="grid min-w-0 gap-1 text-sm wrap-anywhere whitespace-normal">
      <p className="font-medium">{describeEvent(event)}</p>
      <time dateTime={event.occurredAt} className="text-xs text-muted-foreground">
        <DateText value={event.occurredAt} show="dateTime" />
      </time>
      {event.changes.length ? (
        <ul className="list-inside list-disc">
          {event.changes.map((change) => (
            <li key={change.field}>{describeChange(change)}</li>
          ))}
        </ul>
      ) : null}
      {event.note ? <p className="whitespace-pre-wrap">{event.note}</p> : null}
    </div>
  );
}
