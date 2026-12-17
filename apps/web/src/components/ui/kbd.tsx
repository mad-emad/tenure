import type { ComponentProps } from "react";
import { cn } from "@/lib/utils";

// A key hint means something only where there is a keyboard to press it on, so it shows on a
// device with a fine pointer that can hover (a laptop, a desktop) and not on a touch screen; the
// same test as open-focus.
const withKeyboard = "hidden [@media(hover:hover)_and_(pointer:fine)]:inline-flex";

// A keyboard key, after the shadcn Kbd component: a small muted cap that reads as one key and
// inverts inside a tooltip.
export function Kbd({ className, ...props }: ComponentProps<"kbd">) {
  return (
    <kbd
      data-slot="kbd"
      className={cn(
        withKeyboard,
        "pointer-events-none h-5 w-fit min-w-5 items-center justify-center gap-1 rounded-sm bg-muted px-1 font-sans text-xs font-medium text-muted-foreground select-none",
        "in-data-[slot=tooltip-content]:bg-background/20 in-data-[slot=tooltip-content]:text-background",
        className,
      )}
      {...props}
    />
  );
}

/** Keys pressed together, as one group. */
export function KbdGroup({ className, ...props }: ComponentProps<"kbd">) {
  return (
    <kbd
      data-slot="kbd-group"
      className={cn(withKeyboard, "items-center gap-1", className)}
      {...props}
    />
  );
}
