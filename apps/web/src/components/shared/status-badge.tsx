import { cn } from "@/lib/utils";
import { type Status, type StatusTone, statusStyle } from "./status-tones";

const toneClasses: Record<StatusTone, { label: string; line: string }> = {
  warning: { label: "bg-warning-subtle text-warning-foreground", line: "text-warning-line" },
  success: { label: "bg-success-subtle text-success-foreground", line: "text-success-line" },
  info: { label: "bg-info-subtle text-info-foreground", line: "text-info-line" },
  danger: { label: "bg-danger-subtle text-danger-foreground", line: "text-danger-line" },
  neutral: { label: "bg-neutral-subtle text-neutral-foreground", line: "text-neutral-line" },
};

// Four dashed lines that overshoot the label by 3 px and cross at the corners like crop marks.
const lines = [
  "dash-x -start-[3px] -end-[3px] top-0",
  "dash-x -start-[3px] -end-[3px] bottom-0",
  "dash-y -top-[3px] -bottom-[3px] start-0",
  "dash-y -top-[3px] -bottom-[3px] end-0",
] as const;

// The dashed status label (10-interface.md UI-24): takes a status, never a colour.
export function StatusBadge({ status, className }: { status: Status; className?: string }) {
  const { label, tone } = statusStyle(status);
  const classes = toneClasses[tone];
  return (
    <span
      data-slot="status-badge"
      className={cn(
        "relative inline-flex w-fit shrink-0 px-[3px] text-xs font-medium whitespace-nowrap",
        classes.label,
        className,
      )}
    >
      {lines.map((line) => (
        <span
          key={line}
          aria-hidden
          className={cn("pointer-events-none absolute", line, classes.line)}
        />
      ))}
      {label}
    </span>
  );
}
