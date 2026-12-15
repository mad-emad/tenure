"use client";

import { ScrollArea as ScrollAreaPrimitive } from "radix-ui";
import type { ReactNode } from "react";
import { cn } from "@/lib/utils";

// A scroll area whose bar floats over the content instead of taking width, and shows only
// while the pointer is over the area or it is scrolling (UI-51). The sidebar, the notifications
// panel and the search list use it. The thumb is the `border` colour, which the glass of
// popovers lifts so it shows there too. Give the root a max height to let it grow with its content
// up to that height: the viewport inherits it.
export function ScrollArea({
  className,
  viewportClassName,
  scrollbarClassName,
  thumbClassName = "bg-border",
  children,
}: {
  className?: string;
  viewportClassName?: string;
  /** Moves or resizes the bar, as the sidebar does to keep it clear of its rows. */
  scrollbarClassName?: string;
  /** The thumb's colour, for the sidebar's own surface. */
  thumbClassName?: string;
  children: ReactNode;
}) {
  return (
    <ScrollAreaPrimitive.Root
      type="hover"
      className={cn("relative flex min-h-0 flex-col overflow-hidden", className)}
    >
      {/* Radix lays its content out as a table; a block lets rows truncate their words. */}
      <ScrollAreaPrimitive.Viewport
        className={cn(
          "size-full max-h-[inherit] overscroll-contain [&>div]:block!",
          viewportClassName,
        )}
      >
        {children}
      </ScrollAreaPrimitive.Viewport>
      {/* Dragging the bar scrolls; it never drags a drawer the area sits in (UI-60). */}
      <ScrollAreaPrimitive.Scrollbar
        data-drawer-no-drag
        orientation="vertical"
        className={cn(
          "flex w-2 touch-none p-0.5 transition-opacity duration-150 ease-out select-none data-[state=hidden]:opacity-0",
          scrollbarClassName,
        )}
      >
        <ScrollAreaPrimitive.Thumb className={cn("relative flex-1 rounded-full", thumbClassName)} />
      </ScrollAreaPrimitive.Scrollbar>
    </ScrollAreaPrimitive.Root>
  );
}
