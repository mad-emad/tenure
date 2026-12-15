import { CloseCircleIcon } from "@solar-icons/react/linear/close-circle";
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

// Nothing to show (10-interface.md UI-43): a 32 px icon, one sentence, the fixing action.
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
    <div className="flex flex-col items-center justify-center gap-4 px-4 py-12 text-center">
      <Icon aria-hidden className="size-8 text-muted-foreground" />
      <p className="text-sm text-muted-foreground">{title}</p>
      {variant === "no-results" && onClearFilters !== undefined ? (
        <Button variant="outline" onClick={onClearFilters}>
          <CloseCircleIcon aria-hidden />
          Clear filters
        </Button>
      ) : (
        action
      )}
    </div>
  );
}
