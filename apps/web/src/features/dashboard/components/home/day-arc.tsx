import { cn } from "@/lib/utils";
import { type DaySpan, type WorkedSpan, dayProgress } from "../../home-model";

// The working day as an arc from the shift's start to its end, like the sun's path over a day:
// the thin line is the day so far, the thick strokes are the sessions worked, with breaks as
// gaps, and the dot is now. It is a picture of figures the page also says in words, so it is
// hidden from assistive technology.
const centre = { x: 200, y: 200 };
const radius = 180;
const track = `M ${String(centre.x - radius)} ${String(centre.y)} A ${String(radius)} ${String(radius)} 0 0 1 ${String(centre.x + radius)} ${String(centre.y)}`;

function pointAt(progress: number, distance = radius): { x: number; y: number } {
  const angle = Math.PI * progress;
  return {
    x: centre.x - distance * Math.cos(angle),
    y: centre.y - distance * Math.sin(angle),
  };
}

/** Where now sits on the arc's box, as percentages, so a page can place a glow behind it. */
export function arcPoint(progress: number): { x: string; y: string } {
  const point = pointAt(progress);
  return { x: `${String((point.x / 400) * 100)}%`, y: `${String((point.y / 212) * 100)}%` };
}

function hourMarks(span: DaySpan): number[] {
  const marks: number[] = [];
  for (let minute = Math.ceil(span.start / 60) * 60; minute <= span.end; minute += 60) {
    marks.push(dayProgress(minute, span));
  }
  return marks;
}

export function DayArc({
  span,
  nowMinutes,
  worked,
  className,
}: {
  span: DaySpan;
  nowMinutes: number;
  worked: WorkedSpan[];
  className?: string;
}) {
  const progress = dayProgress(nowMinutes, span);
  const inDay = nowMinutes >= span.start && nowMinutes <= span.end;
  const now = pointAt(progress);
  return (
    <svg viewBox="0 0 400 212" aria-hidden className={cn("w-full overflow-visible", className)}>
      {hourMarks(span).map((mark) => {
        const from = pointAt(mark, radius + 9);
        const to = pointAt(mark, radius + 15);
        return (
          <line
            key={mark}
            x1={from.x}
            y1={from.y}
            x2={to.x}
            y2={to.y}
            strokeWidth={1.5}
            strokeLinecap="round"
            className="stroke-muted-foreground/40"
          />
        );
      })}
      <path d={track} fill="none" strokeWidth={2} strokeLinecap="round" className="stroke-border" />
      <path
        d={track}
        fill="none"
        pathLength={1}
        strokeDasharray={`${String(progress)} 1`}
        strokeWidth={2}
        strokeLinecap="round"
        className="stroke-muted-foreground/60"
      />
      {worked.map((session) => {
        const start = dayProgress(session.start, span);
        const length = dayProgress(session.end, span) - start;
        return length < 0.004 ? null : (
          <path
            key={session.start}
            d={track}
            fill="none"
            pathLength={1}
            strokeDasharray={`${String(length)} 1`}
            strokeDashoffset={-start}
            strokeWidth={7}
            strokeLinecap="round"
            className="stroke-foreground"
          />
        );
      })}
      <circle
        cx={now.x}
        cy={now.y}
        r={20}
        className={cn(
          inDay ? "fill-tag-amber/25 motion-safe:animate-pulse" : "fill-muted-foreground/15",
        )}
      />
      <circle
        cx={now.x}
        cy={now.y}
        r={8}
        strokeWidth={3}
        className={cn("stroke-card", inDay ? "fill-tag-amber" : "fill-muted-foreground")}
      />
    </svg>
  );
}
