"use client";

import type { Icon as SolarIcon } from "@solar-icons/react/lib/types";
import { BillListIcon } from "@solar-icons/react/linear/bill-list";
import { ChecklistIcon } from "@solar-icons/react/linear/checklist";
import { ClockCircleIcon } from "@solar-icons/react/linear/clock-circle";
import { PauseIcon } from "@solar-icons/react/linear/pause";
import { PlayIcon } from "@solar-icons/react/linear/play";
import { Sun2Icon } from "@solar-icons/react/linear/sun-2";
import { UserPlusRoundedIcon } from "@solar-icons/react/linear/user-plus-rounded";
import { type ReactNode, useEffect, useState } from "react";
import { DayGauge } from "@/components/shared/day-gauge";
import { StatusBadge } from "@/components/shared/status-badge";
import { Card } from "@/components/ui/card";
import { IconButton } from "@/components/ui/icon-button";

const week = [
  { day: "Mon", hours: 8.2 },
  { day: "Tue", hours: 7.6 },
  { day: "Wed", hours: 8.5 },
  { day: "Thu", hours: 7.9 },
  { day: "Fri", hours: 6.1 },
];

function Attendance() {
  return (
    <>
      <p className="flex items-baseline gap-2">
        <span className="text-4xl font-semibold tracking-tight tabular-nums">38.3</span>
        <span className="text-sm text-muted-foreground">hours this week</span>
      </p>
      <div className="mt-auto flex flex-col gap-2">
        <svg viewBox="0 0 250 120" className="block w-full">
          {week.map(({ day, hours }, index) => (
            <rect
              key={day}
              x={index * 52 + 4}
              y={120 - hours * 14}
              width={34}
              height={hours * 14}
              rx={6}
              className={index === week.length - 1 ? "fill-tag-emerald" : "fill-tag-emerald/30"}
            />
          ))}
        </svg>
        <div className="grid grid-cols-5 text-center text-xs text-muted-foreground">
          {week.map(({ day }) => (
            <span key={day}>{day}</span>
          ))}
        </div>
      </div>
    </>
  );
}

const leave = { taken: 5, booked: 2, waiting: 1, availableNow: 14 };

function Leave() {
  return (
    <>
      <div className="my-auto">
        <DayGauge figures={leave} color="blue" />
      </div>
      <div className="grid grid-cols-3 text-center">
        {(["taken", "booked", "waiting"] as const).map((key) => (
          <div key={key} className="flex flex-col gap-1">
            <span className="text-xs text-muted-foreground capitalize">{key}</span>
            <span className="text-base font-medium tabular-nums">{leave[key]}</span>
          </div>
        ))}
      </div>
    </>
  );
}

/** Lines of a name, a quiet word under it and a value at the end. */
function Lines({ lines }: { lines: { name: string; under: string; end: ReactNode }[] }) {
  return (
    <div className="flex flex-1 flex-col justify-between divide-y">
      {lines.map(({ name, under, end }) => (
        <div key={name} className="flex flex-1 items-center justify-between gap-4">
          <div className="flex flex-col gap-0.5">
            <span className="text-sm font-medium">{name}</span>
            <span className="text-xs text-muted-foreground">{under}</span>
          </div>
          {end}
        </div>
      ))}
    </div>
  );
}

function Approvals() {
  return (
    <Lines
      lines={[
        { name: "Lina Haddad", under: "Annual leave", end: <StatusBadge status="waiting" /> },
        { name: "Omar Nasser", under: "Travel expense", end: <StatusBadge status="approved" /> },
        { name: "Sofia Rossi", under: "Correction", end: <StatusBadge status="approved" /> },
        { name: "Daniel Kim", under: "Loan", end: <StatusBadge status="waiting" /> },
      ]}
    />
  );
}

const amount = (value: string) => <span className="text-sm tabular-nums">{value}</span>;

function Payslip() {
  return (
    <>
      <p className="flex items-baseline gap-2">
        <span className="text-4xl font-semibold tracking-tight tabular-nums">$4,820</span>
        <span className="text-sm text-muted-foreground">net pay</span>
      </p>
      <Lines
        lines={[
          { name: "Base salary", under: "Earning", end: amount("$5,000") },
          { name: "Housing", under: "Earning", end: amount("$600") },
          { name: "Income tax", under: "Deduction", end: amount("−$780") },
        ]}
      />
    </>
  );
}

function Hiring() {
  return (
    <Lines
      lines={[
        { name: "Applied", under: "Product Designer", end: amount("12") },
        { name: "Interview", under: "Product Designer", end: amount("5") },
        { name: "Offer", under: "Data Analyst", end: amount("2") },
        { name: "Hired", under: "Data Analyst", end: amount("1") },
      ]}
    />
  );
}

const features: { title: string; icon: SolarIcon; Body: () => ReactNode }[] = [
  { title: "Leave", icon: Sun2Icon, Body: Leave },
  { title: "Attendance", icon: ClockCircleIcon, Body: Attendance },
  { title: "Approvals", icon: ChecklistIcon, Body: Approvals },
  { title: "Payslip", icon: BillListIcon, Body: Payslip },
  { title: "Hiring", icon: UserPlusRoundedIcon, Body: Hiring },
];

const pace = 3200;

// The features as a deck of cards (10-interface.md UI-76): every few seconds the front card goes
// to the back. The button stops it, and it stays still under reduced motion. The cards are a
// picture of the product with made-up figures, so a screen reader gets one sentence instead.
export function FeatureDeck() {
  const [turns, setTurns] = useState(0);
  const [playing, setPlaying] = useState(true);

  useEffect(() => {
    if (!playing || window.matchMedia("(prefers-reduced-motion: reduce)").matches) {
      return undefined;
    }
    const id = setInterval(() => setTurns((count) => count + 1), pace);
    return () => clearInterval(id);
  }, [playing]);

  const last = features.length - 1;
  return (
    <aside aria-label="Features" className="stage-showcase">
      <p className="sr-only">Leave, attendance, approvals, payslips and hiring.</p>
      <div aria-hidden className="deck">
        {features.map(({ title, icon: Icon, Body }, index) => {
          const place = (((index - turns) % features.length) + features.length) % features.length;
          return (
            <Card
              key={title}
              className="deck-card"
              data-place={place}
              data-shuffled={place === last && turns > 0 ? "" : undefined}
            >
              <div className="flex items-center gap-2 text-base font-semibold">
                <Icon className="size-5" />
                {title}
              </div>
              <div className="flex min-h-0 flex-1 flex-col gap-4">
                <Body />
              </div>
            </Card>
          );
        })}
      </div>
      <IconButton
        label={playing ? "Pause the cards" : "Play the cards"}
        className="absolute end-4 bottom-4 text-muted-foreground motion-reduce:hidden"
        onClick={() => setPlaying(!playing)}
      >
        {playing ? <PauseIcon aria-hidden /> : <PlayIcon aria-hidden />}
      </IconButton>
    </aside>
  );
}
