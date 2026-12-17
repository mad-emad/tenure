"use client";

import { Popover as PopoverPrimitive } from "radix-ui";
import type { ComponentProps } from "react";
import { cn } from "@/lib/utils";
import { focusPopoverOnOpen } from "./open-focus";
import { glassSurface, overlayMotion } from "./surface";

export const Popover = PopoverPrimitive.Root;
export const PopoverTrigger = PopoverPrimitive.Trigger;
/** @public */
export const PopoverAnchor = PopoverPrimitive.Anchor;

// Every popover is a list, a picker or a panel of rows, so it is the glass of menus (UI-52), with
// no border, shadow or arrow. It is as wide as its content: a calendar keeps its own size beside
// a wide field, and a list that should match its field says so (`Combobox`). It keeps 8 px clear
// of the window's edges, so a wide one near the end of a row never touches the glass of the screen.
// On a touch screen it opens with the focus on itself, so a list's search never brings the
// keyboard up unasked (`open-focus`).
export function PopoverContent({
  className,
  align = "start",
  sideOffset = 4,
  collisionPadding = 8,
  onOpenAutoFocus,
  ...props
}: ComponentProps<typeof PopoverPrimitive.Content>) {
  return (
    <PopoverPrimitive.Portal>
      <PopoverPrimitive.Content
        data-slot="popover-content"
        align={align}
        sideOffset={sideOffset}
        collisionPadding={collisionPadding}
        onOpenAutoFocus={(event) => {
          onOpenAutoFocus?.(event);
          focusPopoverOnOpen(event);
        }}
        className={cn(
          glassSurface,
          "z-50 flex max-h-(--radix-popover-content-available-height) max-w-(--radix-popover-content-available-width) flex-col outline-none",
          "origin-(--radix-popover-content-transform-origin)",
          overlayMotion,
          className,
        )}
        {...props}
      />
    </PopoverPrimitive.Portal>
  );
}
