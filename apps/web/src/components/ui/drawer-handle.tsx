import { cn } from "@/lib/utils";

// The grab handle at the top of a drawer (UI-60): a short bar that says the panel came up from
// the bottom edge and can be pulled back down. The strip it sits in is the drawer's grip: a drag
// that starts there always moves the drawer, even when its content has scrolled, and the strip
// reaches 8 px into the padding below it so it is easy to catch. It is hidden from assistive
// technology; Escape, the backdrop and the close button close the drawer too.
export function DrawerHandle({ className }: { className?: string }) {
  return (
    <div
      aria-hidden
      data-drawer-handle
      className={cn(
        "relative z-10 flex h-3 shrink-0 touch-none justify-center pt-2 after:absolute after:inset-x-0 after:top-0 after:h-5",
        className,
      )}
    >
      <span className="h-1 w-10 rounded-full bg-border" />
    </div>
  );
}
