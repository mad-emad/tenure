import { CheckIcon } from "@solar-icons/react/linear/check";
import type { ReactNode } from "react";
import { DayGauge } from "@/components/shared/day-gauge";
import { cn } from "@/lib/utils";

// The five feature cards of the stage (10-interface.md UI-76), landscape, each a small picture of
// one part of the product with made-up figures: a figure on the start side and a picture of its
// own on the end side (a gauge, a week of bars, an approval chain, a stack of monthly payslips, a funnel), and
// an accent colour that the deck's styles turn into a soft corner light with a patch of dots
// (stage.css). They are decorative: the deck is hidden from screen readers. A narrow card (a phone) leaves out its side detail.

export type Accent = "blue" | "emerald" | "amber" | "violet" | "cyan";

type Feature = {
  title: string;
  meta: string;
  accent: Accent;
  Body: () => ReactNode;
};

const leave = { taken: 5, booked: 2, waiting: 1, availableNow: 14 };

// The gauge's own tones, so each figure reads as its part of the arc.
const leaveParts = [
  { key: "booked", label: "Booked", dot: "bg-tag-blue opacity-55" },
  { key: "waiting", label: "Waiting", dot: "bg-tag-blue opacity-30" },
  { key: "taken", label: "Taken", dot: "bg-muted-foreground/30" },
] as const;

function Leave() {
  return (
    <div className="grid flex-1 items-end gap-6 @xs:grid-cols-[1fr_auto]">
      <DayGauge figures={leave} color="blue" />
      <div className="hidden flex-col gap-2 pb-1 @xs:flex">
        {leaveParts.map(({ key, label, dot }) => (
          <div key={key} className="flex items-center gap-2 text-sm">
            <span className={cn("size-2 rounded-full", dot)} />
            <span className="text-muted-foreground">{label}</span>
            <span className="ms-auto ps-4 font-medium tabular-nums">{leave[key]}</span>
          </div>
        ))}
      </div>
    </div>
  );
}

// The figure that leads a card: a large number, what it counts, and a status line under them.
function Figure({ value, label, status }: { value: string; label: string; status: ReactNode }) {
  return (
    <div className="flex flex-col gap-2">
      <span className="text-4xl leading-none font-semibold tracking-tight">{value}</span>
      <span className="text-sm text-muted-foreground">{label}</span>
      <span className="mt-2 flex items-center gap-2 text-xs text-muted-foreground">{status}</span>
    </div>
  );
}

const week = [
  { day: "Mon", hours: 8.2 },
  { day: "Tue", hours: 7.6 },
  { day: "Wed", hours: 8.5 },
  { day: "Thu", hours: 7.9 },
  { day: "Fri", hours: 6.1 },
];

function Attendance() {
  return (
    <div className="grid flex-1 grid-cols-[auto_1fr] items-end gap-6">
      <Figure
        value="38.3"
        label="hours this week"
        status={
          <>
            <span className="size-2 rounded-full bg-tag-emerald" />
            In since 08:52
          </>
        }
      />
      <div className="flex flex-col gap-2">
        <svg viewBox="0 0 250 100" className="block w-full">
          {week.map(({ day, hours }, index) => (
            <rect
              key={day}
              x={index * 52 + 4}
              y={100 - hours * 11.5}
              width={34}
              height={hours * 11.5}
              rx={6}
              className={index === week.length - 1 ? "fill-tag-emerald" : "fill-tag-emerald/25"}
            />
          ))}
        </svg>
        <div className="grid grid-cols-5 text-center text-xs text-muted-foreground">
          {week.map(({ day }) => (
            <span key={day}>
              {day.slice(0, 1)}
              <span className="hidden @xs:inline">{day.slice(1)}</span>
            </span>
          ))}
        </div>
      </div>
    </div>
  );
}

const chain = [
  { initials: "LH", name: "Lina Haddad", state: "Requested", step: "done" },
  { initials: "MF", name: "Mateo Fernández", state: "Approved", step: "done" },
  { initials: "You", name: "You", state: "Waiting", step: "now" },
] as const;

// A request's approval chain: who asked, who approved, and whose turn it is.
function Approvals() {
  return (
    <div className="grid flex-1 grid-cols-[auto_1fr] items-end gap-6">
      <Figure
        value="3"
        label="days off"
        status={
          <>
            <span className="size-2 rounded-full bg-tag-amber" />
            Your turn
          </>
        }
      />
      <ol className="flex flex-col items-end gap-3 @xs:items-stretch">
        {chain.map(({ initials, name, state, step }, index) => (
          <li key={name} className="relative flex items-center gap-3">
            {index < chain.length - 1 ? (
              <span className="absolute start-4 top-8 h-3 w-px bg-border" />
            ) : null}
            <span
              className={cn(
                "flex size-8 shrink-0 items-center justify-center rounded-full text-xs font-medium",
                step === "done"
                  ? "bg-muted"
                  : "border border-dashed border-tag-amber text-tag-amber",
              )}
            >
              {initials}
            </span>
            <span className="hidden min-w-0 flex-col @xs:flex">
              <span className="truncate text-sm font-medium">{name}</span>
              <span className="text-xs text-muted-foreground">{state}</span>
            </span>
            {step === "done" ? (
              <CheckIcon className="ms-auto hidden size-4 shrink-0 text-muted-foreground @xs:block" />
            ) : null}
          </li>
        ))}
      </ol>
    </div>
  );
}

// This month's slip in front of the last two, fanned behind it like the empty state's stack of
// sheets (components/shared/empty-state.tsx): what was earned and taken, ruled off to the net.
const slip = [{ label: "Tax", amount: "−780" }] as const;

const sheet = "absolute rounded-lg border dark:border-foreground/15";

function Payslip() {
  return (
    <div className="grid flex-1 grid-cols-[auto_1fr] items-end gap-4 @xs:gap-6">
      <Figure
        value="$4,110"
        label="net pay"
        status={
          <>
            <span className="size-2 rounded-full bg-tag-violet" />
            Paid Dec 28
          </>
        }
      />
      <div className="relative h-34 w-full max-w-44 justify-self-end">
        <span
          className={cn(
            sheet,
            "end-6 top-0 h-22 w-3/4 -rotate-3 bg-muted px-2.5 py-1.5 text-xs leading-none text-muted-foreground",
          )}
        >
          Oct
        </span>
        <span
          className={cn(
            sheet,
            "end-3 top-6 h-22 w-5/6 -rotate-2 bg-muted px-2.5 py-1.5 text-xs leading-none text-muted-foreground",
          )}
        >
          Nov
        </span>
        <div
          className={cn(
            sheet,
            "shadow-sm end-0 bottom-0 flex w-11/12 flex-col gap-1 bg-card p-2.5 text-xs",
          )}
        >
          <div className="mb-1 flex items-center justify-between">
            <span className="h-1 w-6 rounded-full bg-tag-violet" />
            <span className="text-muted-foreground">Dec</span>
          </div>
          {slip.map(({ label, amount }) => (
            <div key={label} className="flex justify-between gap-2">
              <span className="text-muted-foreground">{label}</span>
              <span className="tabular-nums">{amount}</span>
            </div>
          ))}
          <div className="flex justify-between gap-2 border-t border-dashed border-foreground/20 pt-1 font-semibold">
            <span>Net</span>
            <span className="text-tag-violet tabular-nums">4,110</span>
          </div>
        </div>
      </div>
    </div>
  );
}

// The hiring funnel, each stage a bar narrower than the one before it.
const funnel = [
  { stage: "Applied", count: 12, width: "w-11/12", fill: "bg-tag-cyan/20" },
  { stage: "Interview", count: 5, width: "w-2/3", fill: "bg-tag-cyan/35" },
  { stage: "Offer", count: 2, width: "w-5/12", fill: "bg-tag-cyan/55" },
  { stage: "Hired", count: 1, width: "w-1/4", fill: "bg-tag-cyan text-background" },
] as const;

function Hiring() {
  return (
    <div className="grid flex-1 grid-cols-[auto_1fr] items-end gap-4 @xs:gap-6">
      <Figure
        value="12"
        label="applicants"
        status={
          <>
            <span className="size-2 rounded-full bg-tag-cyan" />1 hired
          </>
        }
      />
      <div className="flex flex-col gap-1">
        {funnel.map(({ stage, count, width, fill }) => (
          <div key={stage} className="grid grid-cols-[1fr_auto] items-center gap-2 @xs:gap-3">
            <span className="flex justify-center">
              <span
                className={cn(
                  "flex h-6 items-center justify-center rounded-sm text-xs font-medium tabular-nums",
                  width,
                  fill,
                )}
              >
                {count}
              </span>
            </span>
            <span className="w-14 text-end text-xs text-muted-foreground @xs:w-16 @xs:text-start">
              {stage}
            </span>
          </div>
        ))}
      </div>
    </div>
  );
}

export const features: Feature[] = [
  { title: "Leave", meta: "This year", accent: "blue", Body: Leave },
  { title: "Attendance", meta: "This week", accent: "emerald", Body: Attendance },
  { title: "Approvals", meta: "Annual leave", accent: "amber", Body: Approvals },
  { title: "Payslip", meta: "December", accent: "violet", Body: Payslip },
  { title: "Hiring", meta: "Product Designer", accent: "cyan", Body: Hiring },
];
