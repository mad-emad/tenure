"use client";

import { ChevronDownIcon } from "lucide-react";
import { Button } from "@/components/ui/button";
import {
  DropdownMenu,
  DropdownMenuContent,
  DropdownMenuItem,
  DropdownMenuSeparator,
  DropdownMenuTrigger,
} from "@/components/ui/dropdown-menu";
import type { DemoPersonKey, GetDemoResponse } from "@/lib/api/generated/model";
import { cn } from "@/lib/utils";
import { firstName, roleLabels, timeLeft } from "../demo-text";

export type DemoBarViewProps = {
  demo: GetDemoResponse;
  now: Date;
  switching: boolean;
  announcement: string;
  onSwitch: (person: DemoPersonKey) => void;
  onStartOver: () => void;
};

function OtherPeople({ demo, onSwitch }: Pick<DemoBarViewProps, "demo" | "onSwitch">) {
  return demo.people
    .filter((card) => card.person !== demo.currentPerson)
    .map((card) => (
      <DropdownMenuItem key={card.person} onSelect={() => onSwitch(card.person)}>
        {card.name} · {roleLabels[card.person]}
      </DropdownMenuItem>
    ));
}

// The demo bar (09-demo.md §4.3, DEMO-32): who the visitor is viewing as, with a menu of the other
// two people; the time left, in the warning style under 15 minutes; Start over. On a phone it
// collapses to one menu holding the switch and Start over. It draws only what it is given; the
// container fetches `GET /api/v1/demo`.
export function DemoBarView({
  demo,
  now,
  switching,
  announcement,
  onSwitch,
  onStartOver,
}: DemoBarViewProps) {
  const current = demo.people.find((card) => card.person === demo.currentPerson);
  const name = current?.name ?? "";
  const left = timeLeft(demo.expiresAt, now);
  const time = (
    <span className={cn(left.soon && "font-medium text-warning-foreground")}>
      Deleted in {left.text}
    </span>
  );
  return (
    <section
      aria-label="Demo controls"
      data-print="hide"
      className="border-b bg-info-subtle px-4 py-1.5 text-sm text-info-foreground"
    >
      <div className="hidden flex-wrap items-center gap-x-4 gap-y-1 md:flex">
        <span className="rounded-sm bg-background px-2 py-0.5 text-xs font-semibold">Demo</span>
        <DropdownMenu>
          <DropdownMenuTrigger asChild>
            <Button variant="ghost" size="sm" disabled={switching}>
              Viewing as {name} · {roleLabels[demo.currentPerson]}
              <ChevronDownIcon aria-hidden />
            </Button>
          </DropdownMenuTrigger>
          <DropdownMenuContent align="start">
            <OtherPeople demo={demo} onSwitch={onSwitch} />
          </DropdownMenuContent>
        </DropdownMenu>
        {time}
        <Button variant="outline" size="sm" className="ms-auto" onClick={onStartOver}>
          Start over
        </Button>
      </div>
      <div className="flex items-center md:hidden">
        <DropdownMenu>
          <DropdownMenuTrigger asChild>
            <Button variant="ghost" size="sm" disabled={switching}>
              Demo · {firstName(name)} · {left.text}
              <ChevronDownIcon aria-hidden />
            </Button>
          </DropdownMenuTrigger>
          <DropdownMenuContent align="start">
            <OtherPeople demo={demo} onSwitch={onSwitch} />
            <DropdownMenuSeparator />
            <DropdownMenuItem onSelect={onStartOver}>Start over</DropdownMenuItem>
          </DropdownMenuContent>
        </DropdownMenu>
      </div>
      {demo.changesLeft === 0 ? (
        <p className="pb-1">
          This demo has reached its limit of changes. Start over to keep exploring.
        </p>
      ) : null}
      <p className="sr-only" aria-live="polite">
        {announcement}
      </p>
    </section>
  );
}
