import { InboxIcon, type LucideIcon, SearchXIcon } from "lucide-react";
import type { ReactNode } from "react";
import { Button } from "@/components/ui/button";

export type EmptyStateProps = {
  variant?: "no-data" | "no-results";
  title: string;
  icon?: LucideIcon;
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
  const Icon = icon ?? (variant === "no-results" ? SearchXIcon : InboxIcon);
  return (
    <div className="flex flex-col items-center justify-center gap-4 px-4 py-12 text-center">
      <Icon aria-hidden className="size-8 text-muted-foreground" />
      <p className="text-sm text-muted-foreground">{title}</p>
      {variant === "no-results" && onClearFilters !== undefined ? (
        <Button variant="outline" onClick={onClearFilters}>
          Clear filters
        </Button>
      ) : (
        action
      )}
    </div>
  );
}
