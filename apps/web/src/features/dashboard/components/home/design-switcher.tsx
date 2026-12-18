"use client";

import { focusRing } from "@/components/ui/focus";
import { cn } from "@/lib/utils";
import { type HomeDesignId, homeDesigns } from "../../home-model";

// The row that switches between the home designs while one is being chosen. It is a tool for
// the review, not part of any design: it sits above the page and scrolls sideways on a phone.
export function DesignSwitcher({
  design,
  onChoose,
}: {
  design: HomeDesignId;
  onChoose: (id: HomeDesignId) => void;
}) {
  return (
    <section
      aria-label="Home design"
      data-print="hide"
      className="mx-auto flex w-full max-w-7xl items-center gap-3 px-4 pt-2 sm:px-6 md:pt-6 lg:px-8"
    >
      <span className="shrink-0 text-xs text-muted-foreground max-sm:sr-only">Home design</span>
      <div className="-mx-1 flex min-w-0 flex-1 [scrollbar-width:none] gap-1.5 overflow-x-auto p-1">
        {homeDesigns.map((option, index) => (
          <button
            key={option.id}
            type="button"
            title={option.idea}
            aria-pressed={option.id === design}
            onClick={() => onChoose(option.id)}
            className={cn(
              "flex h-8 shrink-0 items-center gap-1.5 rounded-full border px-3 text-sm transition-colors duration-150 ease-out",
              focusRing,
              option.id === design
                ? "border-foreground bg-foreground text-background"
                : "border-dashed text-muted-foreground hover:bg-muted hover:text-foreground",
            )}
          >
            {index === 0 ? null : <span className="tabular-nums opacity-60">{index}</span>}
            {option.name}
          </button>
        ))}
      </div>
    </section>
  );
}
