import { cn } from "@/lib/utils";
import type { CalendarCell, CalendarRow } from "../team-calendar";

const weekdays = ["Sun", "Mon", "Tue", "Wed", "Thu", "Fri", "Sat"];

function weekdayOf(date: string): string {
  return weekdays[new Date(`${date}T00:00:00Z`).getUTCDay()] ?? "";
}

const cellStyle: Record<CalendarCell["kind"], string> = {
  leave: "bg-info-subtle text-info-foreground",
  requested: "border border-dashed border-warning-line text-warning-foreground",
  holiday: "bg-neutral-subtle text-neutral-foreground",
};

/** The mark in the cell and its full meaning for screen readers and the tooltip. */
function describe(cell: CalendarCell): { mark: string; text: string } {
  switch (cell.kind) {
    case "leave":
      if (cell.portion === "full") {
        return { mark: "L", text: "On leave" };
      }
      return cell.portion === "morning"
        ? { mark: "AM", text: "On leave, morning" }
        : { mark: "PM", text: "On leave, afternoon" };
    case "requested":
      return { mark: "R", text: "Leave requested" };
    case "holiday":
    default:
      return { mark: "H", text: `Holiday: ${cell.name}` };
  }
}

function Mark({ cell }: { cell: CalendarCell }) {
  const { mark, text } = describe(cell);
  return (
    <span
      title={text}
      className={cn(
        "inline-flex size-8 items-center justify-center rounded-sm text-xs font-semibold",
        cellStyle[cell.kind],
      )}
    >
      <span aria-hidden>{mark}</span>
      <span className="sr-only">{text}</span>
    </span>
  );
}

export function CalendarLegend() {
  const items: CalendarCell[] = [
    { kind: "leave", portion: "full" },
    { kind: "leave", portion: "morning" },
    { kind: "requested" },
    { kind: "holiday", name: "" },
  ];
  const labels = ["Approved leave", "Half day (AM or PM)", "Requested", "Holiday"];
  return (
    <ul
      aria-label="Legend"
      className="flex flex-wrap gap-x-6 gap-y-2 text-sm text-muted-foreground"
    >
      {items.map((cell, index) => (
        <li key={labels[index]} className="flex items-center gap-2">
          <span aria-hidden>
            <Mark cell={cell} />
          </span>
          {labels[index]}
        </li>
      ))}
    </ul>
  );
}

// A dense grid that stays tabular on phones (UI-57): it scrolls sideways inside its own
// bordered region with the names fixed at the start edge; the page never scrolls sideways.
// `relative` keeps the cells' screen-reader text inside that region, or it widens the page.
export function CalendarGrid({
  label,
  dates,
  rows,
  today,
}: {
  label: string;
  dates: string[];
  rows: CalendarRow[];
  today: string;
}) {
  return (
    <section
      aria-label={label}
      className="relative overflow-x-auto rounded-lg border bg-card outline-none focus-visible:ring-2 focus-visible:ring-ring"
    >
      <table className="w-full border-separate border-spacing-0 text-sm">
        <caption className="sr-only">{label}</caption>
        <thead>
          <tr>
            <th
              scope="col"
              className="sticky start-0 z-10 border-e border-b bg-card px-4 py-2 text-start font-medium text-muted-foreground"
            >
              Person
            </th>
            {dates.map((date) => (
              <th
                key={date}
                scope="col"
                className={cn(
                  "border-b px-1 py-2 text-center text-xs font-medium text-muted-foreground",
                  date === today && "bg-muted text-foreground",
                )}
              >
                <span className="block">{weekdayOf(date)}</span>
                <span className="block tabular-nums">{Number(date.slice(8))}</span>
              </th>
            ))}
          </tr>
        </thead>
        <tbody>
          {rows.map((row) => (
            <tr key={row.id}>
              <th
                scope="row"
                className="sticky start-0 z-10 max-w-48 truncate border-e border-b bg-card px-4 py-2 text-start font-medium"
              >
                {row.name}
              </th>
              {dates.map((date) => {
                const cell = row.cells.get(date);
                return (
                  <td
                    key={date}
                    className={cn("border-b px-1 py-1 text-center", date === today && "bg-muted")}
                  >
                    {cell === undefined ? null : <Mark cell={cell} />}
                  </td>
                );
              })}
            </tr>
          ))}
        </tbody>
      </table>
    </section>
  );
}
