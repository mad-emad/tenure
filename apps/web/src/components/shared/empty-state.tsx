import { EraserIcon } from "@solar-icons/react/linear/eraser";
import { InboxIcon } from "@solar-icons/react/linear/inbox";
import { MagnifierXIcon } from "@solar-icons/react/linear/magnifier-x";
import type { Icon as SolarIcon } from "@solar-icons/react/lib/types";
import type { ReactNode } from "react";
import { Button } from "@/components/ui/button";

export type EmptyStateProps = {
  variant?: "no-data" | "no-results";
  title: string;
  /** The icon of what is missing, for `no-data`; `no-results` always shows the magnifier. */
  icon?: SolarIcon;
  /** The fixing action, when the viewer may take it. */
  action?: ReactNode;
  /** For `no-results`: clears the filters and search. */
  onClearFilters?: () => void;
};

// The picture of an empty place: a small stack of blank records, the front one carrying the icon
// of what would be there, so each card's empty state is its own while all share one shape. The
// sheets behind are muted rather than faded, and in dark mode every sheet's edge is a step lighter
// than the hairline, so the stack reads as depth in both themes; the
// stack fans out a little when the pointer comes near. Corners are concentric: the 8 px inset
// takes the front card's `rounded-lg` down to the tile's `rounded-sm` (UI-13).
function EmptyArt({ icon: Icon }: { icon: SolarIcon }) {
  const sheet = "absolute inset-x-0 mx-auto rounded-lg border dark:border-foreground/15";
  const fan = "transition-transform duration-300 ease-out";
  return (
    <div aria-hidden className="relative h-16 w-32">
      <span
        className={`${sheet} ${fan} top-0 h-12 w-24 bg-muted group-hover/empty:-translate-y-2`}
      />
      <span
        className={`${sheet} ${fan} top-2 h-12 w-28 bg-muted group-hover/empty:-translate-y-1`}
      />
      <span className={`${sheet} shadow-sm bottom-0 flex h-12 w-32 items-center gap-2 bg-card p-2`}>
        <span className="flex size-8 shrink-0 items-center justify-center rounded-sm bg-muted text-muted-foreground">
          <Icon className="size-4" />
        </span>
        <span className="flex flex-1 flex-col gap-2">
          <span className="h-2 w-3/4 rounded-full bg-muted" />
          <span className="h-2 w-1/2 rounded-full bg-muted" />
        </span>
      </span>
    </div>
  );
}

// Nothing to show (10-interface.md UI-43): the picture of what is missing, one sentence, the
// fixing action.
export function EmptyState({
  variant = "no-data",
  title,
  icon,
  action,
  onClearFilters,
}: EmptyStateProps) {
  // "Nothing matches" looks the same everywhere; a list that is simply empty shows its own icon.
  const Icon = variant === "no-results" ? MagnifierXIcon : (icon ?? InboxIcon);
  return (
    <div className="group/empty flex flex-1 flex-col items-center justify-center gap-4 px-4 py-8 text-center">
      <EmptyArt icon={Icon} />
      <p className="text-sm font-medium text-pretty">{title}</p>
      {variant === "no-results" && onClearFilters !== undefined ? (
        <Button variant="outline" onClick={onClearFilters}>
          <EraserIcon aria-hidden />
          Clear filters
        </Button>
      ) : (
        action
      )}
    </div>
  );
}
