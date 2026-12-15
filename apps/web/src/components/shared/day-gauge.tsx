import { formatDays } from "@/lib/format";
import { cn } from "@/lib/utils";
import { type TagColor, tagMarks } from "./tag-dot";

type Figures = { taken: number; booked: number; waiting: number; availableNow: number };
type Tone = "available" | "waiting" | "booked" | "taken";

const markCount = 40;

/**
 * The 40 marks of the gauge from its start: what is available, then what waits, is booked and is
 * taken, so the days run out from the far end. All are "taken", the empty track, when the year
 * holds no day at all.
 */
export function gaugeMarks(figures: Figures): Tone[] {
  const parts: [Tone, number][] = [
    ["available", Math.max(figures.availableNow, 0)],
    ["waiting", Math.max(figures.waiting, 0)],
    ["booked", Math.max(figures.booked, 0)],
    ["taken", Math.max(figures.taken, 0)],
  ];
  const total = parts.reduce((sum, [, days]) => sum + days, 0);
  return Array.from({ length: markCount }, (_, index) => {
    const at = ((index + 0.5) / markCount) * total;
    let end = 0;
    for (const [tone, days] of parts) {
      end += days;
      if (at < end) {
        return tone;
      }
    }
    return "taken";
  });
}

// What is left is in the policy's colour, what is promised in the same colour fainter, and what
// is gone in grey.
const tones: Record<Tone, string | undefined> = {
  available: undefined,
  waiting: "opacity-30",
  booked: "opacity-55",
  taken: "text-muted-foreground/30",
};

const centre = { x: 100, y: 96 };

/** One mark of the arc, at `share` of the way from its start (0) to its end (1). */
function markLine(share: number) {
  const angle = Math.PI * (1 - share);
  const point = (radius: number) => ({
    x: Math.round((centre.x + radius * Math.cos(angle)) * 100) / 100,
    y: Math.round((centre.y - radius * Math.sin(angle)) * 100) / 100,
  });
  const from = point(74);
  const to = point(92);
  return { x1: from.x, y1: from.y, x2: to.x, y2: to.y };
}

// A year's days as a half circle of marks around the days available now (10-interface.md UI-77).
// The marks are decorative: the figures stand beside them.
export function DayGauge({ figures, color }: { figures: Figures; color: TagColor }) {
  const [days, unit] = formatDays(figures.availableNow).split(" ");
  return (
    <div className="relative mx-auto w-full max-w-64">
      <svg
        aria-hidden
        viewBox="0 0 200 100"
        strokeWidth={3}
        strokeLinecap="round"
        stroke="currentColor"
        className={cn("block w-full rtl:-scale-x-100", tagMarks[color])}
      >
        {gaugeMarks(figures).map((tone, index) => {
          const share = index / (markCount - 1);
          return <line key={share} {...markLine(share)} className={tones[tone]} />;
        })}
      </svg>
      <p className="absolute inset-x-0 bottom-0 flex flex-col items-center gap-1">
        <span className="text-4xl leading-none font-semibold tracking-tight tabular-nums">
          {days}
        </span>{" "}
        <span className="text-sm text-muted-foreground">{unit} available</span>
      </p>
    </div>
  );
}
