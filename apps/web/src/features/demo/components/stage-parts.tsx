import type { Icon as SolarIcon } from "@solar-icons/react/lib/types";
import type { ReactNode } from "react";
import { cn } from "@/lib/utils";

// One part of a stage screen arriving: it fades in and rises 8 px, each part 70 ms after the one
// before it, so a screen assembles from the top down. No motion under reduced motion.
export function Arrive({
  order,
  className,
  children,
}: {
  order: number;
  className?: string;
  children: ReactNode;
}) {
  return (
    <div
      className={cn(
        "motion-safe:animate-in motion-safe:duration-500 motion-safe:ease-out motion-safe:fade-in-0 motion-safe:fill-mode-both motion-safe:slide-in-from-bottom-2",
        className,
      )}
      style={{ animationDelay: `${String(order * 70)}ms` }}
    >
      {children}
    </div>
  );
}

/** The quiet label above a stage heading: an icon and a few words. */
export function Eyebrow({ icon: Icon, children }: { icon: SolarIcon; children: ReactNode }) {
  return (
    <p className="demo-stage-tile inline-flex w-fit items-center gap-2 px-3 py-1.5 text-xs font-medium text-muted-foreground">
      <Icon aria-hidden className="size-4" />
      {children}
    </p>
  );
}

export type StageFact = { icon: SolarIcon; title: string; text: string };

/** Three or so facts under a stage's call to action, each an icon tile, a title and a line. */
export function StageFacts({ facts }: { facts: StageFact[] }) {
  return (
    <ul className="demo-stage-card flex flex-col divide-y divide-border">
      {facts.map((fact) => (
        <li key={fact.title} className="flex items-center gap-3 p-4">
          <span
            aria-hidden
            className="demo-stage-tile flex size-9 shrink-0 items-center justify-center"
          >
            <fact.icon className="size-4" />
          </span>
          <span className="flex min-w-0 flex-col">
            <span className="text-sm font-medium">{fact.title}</span>
            <span className="text-sm text-muted-foreground">{fact.text}</span>
          </span>
        </li>
      ))}
    </ul>
  );
}
