import { Avatar } from "@/components/shared/avatar";
import { cn } from "@/lib/utils";
import type { CalendarCell, CalendarRow } from "../team-calendar";

const letters = ["S", "M", "T", "W", "T", "F", "S"];
const names = ["Sunday", "Monday", "Tuesday", "Wednesday", "Thursday", "Friday", "Saturday"];

function weekdayOf(date: string): number {
  return new Date(`${date}T00:00:00Z`).getUTCDay();
}

const weekend = (date: string): boolean => weekdayOf(date) === 0 || weekdayOf(date) === 6;

// One colour per state, the same in both themes: blue for approved leave, a dashed amber outline
// for leave still waiting, a quiet grey for a holiday.
const barStyle: Record<CalendarCell["kind"], string> = {
  leave: "bg-tag-blue",
  requested: "border border-dashed border-tag-amber bg-tag-amber/15",
  holiday: "bg-foreground/15",
};

/** A cell's meaning, for screen readers and the tooltip. */
function describe(cell: CalendarCell): string {
  switch (cell.kind) {
    case "leave":
      if (cell.portion === "full") {
        return "On leave";
      }
      return cell.portion === "morning" ? "On leave, morning" : "On leave, afternoon";
    case "requested":
      return "Leave requested";
    case "holiday":
    default:
      return `Holiday: ${cell.name}`;
  }
}

/** What joins two neighbouring days into one bar: the same state, both whole days. */
function runKey(cell: CalendarCell | undefined): string | null {
  if (cell === undefined || (cell.kind === "leave" && cell.portion !== "full")) {
    return null;
  }
  return cell.kind === "holiday" ? `holiday/${cell.name}` : cell.kind;
}

/** Half a cell for a half day: at the start for the morning, at the end for the afternoon. */
function halfShape(cell: CalendarCell): string | undefined {
  if (cell.kind !== "leave" || cell.portion === "full") {
    return undefined;
  }
  return cell.portion === "afternoon" ? "ms-auto w-1/2" : "w-1/2";
}

// A day's bar: days in a row of the same state join into one pill, rounded only where the run
// starts and ends; a half day is half a cell, at the start for the morning and at the end for the
// afternoon.
function Bar({
  cell,
  before,
  after,
}: {
  cell: CalendarCell;
  before: CalendarCell | undefined;
  after: CalendarCell | undefined;
}) {
  const text = describe(cell);
  const key = runKey(cell);
  const starts = key === null || runKey(before) !== key;
  const ends = key === null || runKey(after) !== key;
  return (
    <span
      title={text}
      className={cn(
        "block h-5",
        barStyle[cell.kind],
        starts && "ms-1 rounded-s-full",
        ends && "me-1 rounded-e-full",
        // A dashed run keeps one outline: the joins inside it are not drawn.
        cell.kind === "requested" && cn(!starts && "border-s-0", !ends && "border-e-0"),
        halfShape(cell),
      )}
    >
      <span className="sr-only">{text}</span>
    </span>
  );
}

const legend: { label: string; cell: CalendarCell; className?: string }[] = [
  { label: "On leave", cell: { kind: "leave", portion: "full" } },
  { label: "Half day", cell: { kind: "leave", portion: "full" }, className: "w-2.5" },
  { label: "Requested", cell: { kind: "requested" } },
  { label: "Holiday", cell: { kind: "holiday", name: "" } },
];

export function CalendarLegend() {
  return (
    <ul
      aria-label="Legend"
      className="flex flex-wrap items-center gap-x-4 gap-y-2 text-xs text-muted-foreground"
    >
      {legend.map((item) => (
        <li key={item.label} className="flex items-center gap-2">
          <span
            aria-hidden
            className={cn("h-2.5 w-5 rounded-full", barStyle[item.cell.kind], item.className)}
          />
          {item.label}
        </li>
      ))}
    </ul>
  );
}

// Where the month is wider than its region (a phone), the region opens with today in the middle
// instead of the 1st; on a wide screen nothing scrolls, so nothing moves.
const centreToday = (node: HTMLElement | null) => {
  node?.scrollIntoView({ inline: "center", block: "nearest" });
};

// A day's column head: the weekday's letter over the number, today's number in a filled circle.
function DayHead({ date, today }: { date: string; today: boolean }) {
  return (
    <th
      ref={today ? centreToday : undefined}
      scope="col"
      className={cn(
        "px-0 pb-2 text-center text-xs font-normal text-muted-foreground",
        weekend(date) && "bg-muted/50",
      )}
    >
      <span aria-hidden className="block">
        {letters[weekdayOf(date)]}
      </span>
      <span className="sr-only">{names[weekdayOf(date)]} </span>
      <span
        className={cn(
          "mx-auto mt-1 flex size-6 items-center justify-center rounded-full font-medium tabular-nums",
          today ? "bg-foreground text-background" : "text-foreground",
        )}
      >
        {Number(date.slice(8))}
      </span>
    </th>
  );
}

// The month as a timeline (UI-57): one row per person, one equal column per day with the weekday's
// letter over its number, the weekend tinted and today's number in a filled circle. It stays a
// real table and scrolls sideways inside its own region with the names fixed at the start edge;
// the page never scrolls sideways. `relative` keeps the cells' screen-reader text inside that
// region, or it widens the page.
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
      className="relative overflow-x-auto outline-none focus-visible:ring-2 focus-visible:ring-ring"
    >
      <table className="w-full border-separate border-spacing-0 text-sm">
        <caption className="sr-only">{label}</caption>
        <thead>
          <tr>
            <th
              scope="col"
              className="sticky start-0 z-10 bg-card px-4 pb-2 text-start text-xs font-medium text-muted-foreground md:px-6"
            >
              Person
            </th>
            {dates.map((date) => (
              <DayHead key={date} date={date} today={date === today} />
            ))}
          </tr>
        </thead>
        <tbody>
          {rows.map((row) => (
            <tr key={row.id} className="group">
              <th
                scope="row"
                className="sticky start-0 z-10 border-t bg-card px-4 py-2 text-start font-medium md:px-6"
              >
                <span className="flex max-w-32 items-center gap-2 sm:max-w-48">
                  <Avatar name={row.name} pictureUrl={row.pictureUrl} size={24} decorative />
                  <span className="truncate">{row.name}</span>
                </span>
              </th>
              {dates.map((date, index) => {
                const cell = row.cells.get(date);
                return (
                  <td
                    key={date}
                    className={cn(
                      "min-w-7 border-t p-0 group-hover:bg-muted/50",
                      weekend(date) && "bg-muted/50",
                    )}
                  >
                    {cell === undefined ? null : (
                      <Bar
                        cell={cell}
                        before={row.cells.get(dates[index - 1] ?? "")}
                        after={row.cells.get(dates[index + 1] ?? "")}
                      />
                    )}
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
