import type { ReactNode } from "react";
import { Card } from "@/components/ui/card";
import { focusRing } from "@/components/ui/focus";
import { Skeleton } from "@/components/ui/skeleton";
import { cn } from "@/lib/utils";

export type Figure = {
  label: string;
  /** The figure, already formatted (`Money`, a count); left out while it loads. */
  value?: ReactNode;
  /** A quiet line beside the figure that says what it adds up to. */
  note?: ReactNode;
  /** Makes the figure a toggle that narrows the list under it; `pressed` says it is the one on. */
  onPress?: () => void;
  pressed?: boolean;
};

const cell =
  "flex w-full min-w-0 items-center justify-between gap-4 px-4 py-3 text-start sm:flex-col sm:items-start sm:justify-start sm:gap-2 sm:p-6";

function FigureText({ figure }: { figure: Figure }) {
  return (
    <>
      <span className="text-sm text-muted-foreground">{figure.label}</span>
      <span className="flex min-w-0 items-baseline gap-2">
        {figure.value === undefined ? (
          <Skeleton className="h-7 w-12 sm:h-8" />
        ) : (
          <span className="text-lg font-semibold tabular-nums sm:text-2xl">{figure.value}</span>
        )}
        {figure.note === undefined ? null : (
          <span className="truncate text-sm text-muted-foreground">{figure.note}</span>
        )}
      </span>
    </>
  );
}

// The few figures a page opens with, in one band: side by side from `sm`, each a label over its
// figure, and on a phone one under the other, the label at the start of a line and the figure at
// its end, so three figures take three lines and not three cards.
export function FigureStrip({ label, figures }: { label: string; figures: Figure[] }) {
  return (
    <Card flush className="overflow-hidden">
      <ul
        aria-label={label}
        className="grid grid-cols-1 divide-y sm:auto-cols-fr sm:grid-flow-col sm:divide-x sm:divide-y-0"
      >
        {figures.map((figure) => (
          <li key={figure.label} className="min-w-0">
            {figure.onPress === undefined ? (
              <div className={cell}>
                <FigureText figure={figure} />
              </div>
            ) : (
              <button
                type="button"
                aria-pressed={figure.pressed === true}
                onClick={figure.onPress}
                className={cn(
                  cell,
                  focusRing,
                  "transition-colors duration-150 ease-out hover:bg-accent aria-pressed:bg-accent",
                )}
              >
                <FigureText figure={figure} />
              </button>
            )}
          </li>
        ))}
      </ul>
    </Card>
  );
}
