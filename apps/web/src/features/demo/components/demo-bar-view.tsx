"use client";

import { AltArrowDownIcon } from "@solar-icons/react/linear/alt-arrow-down";
import { StopwatchIcon } from "@solar-icons/react/linear/stopwatch";
import { RestartIcon } from "@solar-icons/react/linear/restart";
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
import { clockText, firstName, roleLabels, timeLeft } from "../demo-text";
import { useNow } from "../hooks/use-now";
import art from "./demo-bar.module.css";

export type DemoBarViewProps = {
  demo: GetDemoResponse;
  now: Date;
  switching: boolean;
  announcement: string;
  onSwitch: (person: DemoPersonKey) => void;
  onStartOver: () => void;
};

/** The sky of the band without its controls, while the demo loads. */
export function DemoBarPlaceholder() {
  return (
    <div data-print="hide" className={cn(art.sky, "-mb-3 h-22 shrink-0 md:rounded-t-xl")}>
      <Sky />
    </div>
  );
}

// The sign-in scene as a band: the sun (light) or moon (dark) rising over a ridge at the start
// edge, grain, and stars at night. The band is dark in both themes, so it takes the dark tokens
// and its text is always white.
function LiveLabel() {
  return (
    <div className="flex flex-1 basis-0 items-center gap-2 font-medium whitespace-nowrap">
      <span aria-hidden className="size-1.5 rounded-full bg-success-foreground" />
      <span className="max-sm:hidden">Live demo</span>
      <span className="sm:hidden">Demo</span>
    </div>
  );
}

function Sky() {
  return (
    <div aria-hidden className={art.skyArt}>
      <div className={art.skySun} />
      <div className={art.skyMoon} />
      <div className={art.skyRidge} />
    </div>
  );
}

// The other two people; below `lg` also Start over, which has no room in the band there, and on
// a tablet, where the band has no room for the time left either, the time left beside it as a
// running clock.
function SwitchMenu({
  demo,
  onSwitch,
  onStartOver,
}: Pick<DemoBarViewProps, "demo" | "onSwitch" | "onStartOver">) {
  return (
    <DropdownMenuContent align="end">
      {demo.people
        .filter((card) => card.person !== demo.currentPerson)
        .map((card) => (
          <DropdownMenuItem key={card.person} onSelect={() => onSwitch(card.person)}>
            {card.name} · {roleLabels[card.person]}
          </DropdownMenuItem>
        ))}
      <DropdownMenuSeparator className="xl:hidden" />
      <DropdownMenuItem className="xl:hidden" onSelect={onStartOver}>
        <RestartIcon aria-hidden />
        Start over
        <MenuClock expiresAt={demo.expiresAt} />
      </DropdownMenuItem>
    </DropdownMenuContent>
  );
}

// Mounted only while the menu is open, so the band itself keeps its once-a-minute tick. The band
// still announces the time left to a screen reader, so the clock is drawn for the eye only.
function MenuClock({ expiresAt }: { expiresAt: string }) {
  const now = useNow(1000);
  return (
    <span
      aria-hidden
      className={cn(
        "ms-auto hidden items-center gap-1.5 ps-4 text-muted-foreground tabular-nums md:max-lg:flex",
        timeLeft(expiresAt, now).soon && "text-warning-foreground",
      )}
    >
      <StopwatchIcon className="size-4" />
      {clockText(expiresAt, now)}
    </span>
  );
}

// The switcher: "Viewing as Amara Okafor · HR Admin" from `lg`, "Amara · HR Admin" on a tablet and
// "View as" in the phone's app header (`compact`), with the menu of the other two people.
export function DemoSwitch({
  demo,
  switching,
  onSwitch,
  onStartOver,
  compact = false,
  className,
}: Pick<DemoBarViewProps, "demo" | "switching" | "onSwitch" | "onStartOver"> & {
  compact?: boolean;
  className?: string;
}) {
  const name = demo.people.find((card) => card.person === demo.currentPerson)?.name ?? "";
  const role = roleLabels[demo.currentPerson];
  return (
    <DropdownMenu>
      <DropdownMenuTrigger asChild>
        <Button
          variant={compact ? "ghost" : "secondary"}
          disabled={switching}
          aria-label={`Viewing as ${name} · ${role}`}
          className={cn("min-w-0 gap-1.5 px-3 font-normal", className)}
        >
          {compact ? (
            <span className="font-medium">View as</span>
          ) : (
            <>
              <span className="hidden text-muted-foreground lg:inline">Viewing as</span>
              <span className="hidden font-medium lg:inline">{name}</span>
              <span className="hidden text-muted-foreground lg:inline">· {role}</span>
              <span className="truncate font-medium lg:hidden">{firstName(name)}</span>
              <span className="text-muted-foreground lg:hidden">· {role}</span>
            </>
          )}
          <AltArrowDownIcon aria-hidden className="text-muted-foreground" />
        </Button>
      </DropdownMenuTrigger>
      <SwitchMenu demo={demo} onSwitch={onSwitch} onStartOver={onStartOver} />
    </DropdownMenu>
  );
}

// The demo bar (09-demo.md §4.3, DEMO-32): who the visitor is viewing as, with a menu of the other
// two people; the time left, in the warning style under 15 minutes; Start over. From `lg` all of
// it sits in the band, the switcher in the centre. On a tablet the switcher, with the first name,
// moves to the end edge and its menu holds Start over and the time left. On a phone the switcher
// moves to the app header as "View as" (`DemoHeaderSwitch`) and the band keeps the Demo label and
// the time left. It draws only what it is given; the container fetches `GET /api/v1/demo`.
export function DemoBarView({
  demo,
  now,
  switching,
  announcement,
  onSwitch,
  onStartOver,
}: DemoBarViewProps) {
  const left = timeLeft(demo.expiresAt, now);
  return (
    // `shrink-0`: from `md` the content panel has a fixed height and scrolls, so a flex child
    // whose drawing is all positioned would otherwise shrink to nothing.
    <section
      aria-label="Demo controls"
      data-print="hide"
      className={cn(
        art.sky,
        "dark -mb-3 shrink-0 ps-22 pe-4 text-sm text-foreground md:rounded-t-xl md:pe-3",
      )}
    >
      <Sky />
      {/* 64 px tall: the 40 px buttons sit 12 px from the top, the bottom and the end edge. */}
      {/* From `lg` the start and end groups share the free width equally, so the switcher sits in */}
      {/* the centre; on a tablet it follows the empty end group to the end edge. */}
      <div className="flex h-16 items-center gap-3">
        <LiveLabel />
        <DemoSwitch
          demo={demo}
          switching={switching}
          onSwitch={onSwitch}
          onStartOver={onStartOver}
          className="max-md:hidden md:max-lg:order-last"
        />
        <div className="flex flex-1 basis-0 items-center justify-end gap-3">
          <span className="flex shrink-0 items-center gap-2 text-foreground/80 md:max-lg:sr-only">
            <StopwatchIcon aria-hidden className="size-4 shrink-0" />
            <span
              className={cn(
                "whitespace-nowrap tabular-nums",
                left.soon && "font-medium text-warning-foreground",
              )}
            >
              <span className="max-lg:hidden">Deleted in {left.text}</span>
              <span className="lg:hidden">{left.text}</span>
            </span>
          </span>
          <Button variant="outline" className="hidden xl:inline-flex" onClick={onStartOver}>
            <RestartIcon aria-hidden />
            Start over
          </Button>
        </div>
      </div>
      {demo.changesLeft === 0 ? (
        <p className="pb-2 text-sm text-pretty text-foreground/80">
          This demo has reached its limit of changes. Start over to keep exploring.
        </p>
      ) : null}
      {/* The 24 px strip where the sky fades into the page, over the page's own top padding. */}
      <div aria-hidden className="h-6" />
      <p className="sr-only" aria-live="polite">
        {announcement}
      </p>
    </section>
  );
}
