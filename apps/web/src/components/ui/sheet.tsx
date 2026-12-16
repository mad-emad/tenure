"use client";

import { Dialog as SheetPrimitive } from "radix-ui";
import type { ComponentProps } from "react";
import { cn } from "@/lib/utils";
import { DialogOverlay, focusFrame, OverlayClose, phoneDrawer } from "./dialog";
import { DrawerHandle } from "./drawer-handle";
import { ScrollArea } from "./scroll-area";
import { useDrawerDrag } from "./use-drawer-drag";

export const Sheet = SheetPrimitive.Root;
/** @public */
export const SheetTrigger = SheetPrimitive.Trigger;
/** @public */
export const SheetClose = SheetPrimitive.Close;

// The drawer: floating 8 px from the screen's sides and bottom, like the phone's dialogs.
const drawerFrame = "inset-x-2 bottom-2 max-h-overlay rounded-xl border";

// Sides are logical: `start` and `end` follow the document direction (UI-66).
const sides = {
  // A panel at the end edge from `sm`. Below it there is one way a surface arrives on a phone:
  // from the bottom, as the same drawer the dialogs are, with the handle and the drag.
  end: cn(
    "max-sm:inset-x-2 max-sm:bottom-2 max-sm:max-h-overlay max-sm:rounded-xl max-sm:border",
    "max-sm:data-[state=closed]:slide-out-to-bottom max-sm:data-[state=open]:slide-in-from-bottom",
    "sm:inset-y-0 sm:end-0 sm:h-dvh sm:max-h-dvh sm:w-full sm:max-w-md sm:border-s",
    "sm:data-[state=closed]:slide-out-to-end sm:data-[state=open]:slide-in-from-end",
  ),
  start:
    "inset-y-0 start-0 h-dvh max-h-dvh w-full border-e sm:max-w-md data-[state=closed]:slide-out-to-start data-[state=open]:slide-in-from-start",
  bottom: cn(
    drawerFrame,
    "data-[state=closed]:slide-out-to-bottom data-[state=open]:slide-in-from-bottom",
  ),
} as const;

export type SheetContentProps = Omit<ComponentProps<typeof SheetPrimitive.Content>, "ref"> & {
  side?: keyof typeof sides;
  showClose?: boolean;
  /**
   * Whether the sheet's content sits in a scroll area whose bar floats inside it (UI-51). Off for a
   * sheet that lays out its own scrolling, such as the sidebar on a phone.
   */
  scroll?: boolean;
};

// A bottom sheet is a drawer like the phone's dialogs, and drags the same way (UI-60); so is an
// end sheet below `sm`.
export function SheetContent({
  className,
  children,
  side = "end",
  showClose = true,
  scroll = true,
  onPointerDown,
  onOpenAutoFocus,
  ...props
}: SheetContentProps) {
  const drawer = useDrawerDrag(() => side === "bottom" || (side === "end" && phoneDrawer()));
  return (
    <SheetPrimitive.Portal>
      <DialogOverlay ref={drawer.overlayRef} />
      <SheetPrimitive.Content
        ref={drawer.contentRef}
        onPointerDown={(event) => {
          onPointerDown?.(event);
          drawer.onPointerDown(event);
        }}
        onOpenAutoFocus={(event) => {
          onOpenAutoFocus?.(event);
          focusFrame(event);
        }}
        data-slot="sheet-content"
        className={cn(
          "fixed z-50 flex flex-col overflow-hidden bg-popover text-popover-foreground shadow-overlay outline-none",
          "duration-300 ease-drawer data-[state=closed]:animate-out data-[state=closed]:duration-200 data-[state=open]:animate-in",
          sides[side],
          className,
        )}
        {...props}
      >
        {side === "bottom" ? <DrawerHandle /> : null}
        {side === "end" ? <DrawerHandle className="sm:hidden" /> : null}
        {scroll ? (
          <ScrollArea className="max-h-[inherit]">
            {/* The close button sits in the scrolled body, so content never slides under it. */}
            <div className="relative flex flex-col gap-4">
              {children}
              {showClose ? <OverlayClose /> : null}
            </div>
          </ScrollArea>
        ) : (
          <>
            {children}
            {showClose ? <OverlayClose /> : null}
          </>
        )}
      </SheetPrimitive.Content>
    </SheetPrimitive.Portal>
  );
}

// The header sits 16 px above the body, the content's own gap, as in the centred dialog; its end
// padding keeps the title clear of the close button.
export function SheetHeader({ className, ...props }: ComponentProps<"div">) {
  return <div className={cn("flex flex-col gap-2 p-6 pe-14 pb-0", className)} {...props} />;
}

/** The sheet's content under its header, 24 px in from the sides and the foot (UI-15). */
export function SheetBody({ className, ...props }: ComponentProps<"div">) {
  return <div className={cn("flex flex-col gap-4 px-6 pb-6", className)} {...props} />;
}

export function SheetTitle({ className, ...props }: ComponentProps<typeof SheetPrimitive.Title>) {
  return (
    <SheetPrimitive.Title
      className={cn("text-lg leading-none font-semibold", className)}
      {...props}
    />
  );
}

export function SheetDescription({
  className,
  ...props
}: ComponentProps<typeof SheetPrimitive.Description>) {
  return (
    <SheetPrimitive.Description
      className={cn("text-sm text-muted-foreground", className)}
      {...props}
    />
  );
}
