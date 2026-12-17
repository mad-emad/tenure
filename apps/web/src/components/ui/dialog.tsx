"use client";

import { CloseIcon } from "@solar-icons/react/linear/close";
import { Dialog as DialogPrimitive } from "radix-ui";
import type { ComponentProps } from "react";
import { cn } from "@/lib/utils";
import { IconButton } from "./icon-button";
import { ScrollArea } from "./scroll-area";
import { useDrawerDrag } from "./use-drawer-drag";

export const Dialog = DialogPrimitive.Root;
/** @public */
export const DialogTrigger = DialogPrimitive.Trigger;
/** @public */
export const DialogClose = DialogPrimitive.Close;

// The backdrop shared by dialogs and sheets: `overlay` at 80% with a 4 px blur (section 2.6).
export function DialogOverlay({
  className,
  ...props
}: ComponentProps<typeof DialogPrimitive.Overlay>) {
  return (
    <DialogPrimitive.Overlay
      data-slot="dialog-overlay"
      className={cn(
        "fixed inset-0 z-50 bg-overlay/80 backdrop-blur-xs",
        "duration-200 ease-out data-[state=closed]:animate-out data-[state=closed]:fade-out-0 data-[state=open]:animate-in data-[state=open]:fade-in-0",
        className,
      )}
      {...props}
    />
  );
}

const sizes = {
  sm: "sm:max-w-md",
  default: "sm:max-w-lg md:max-w-dialog",
  // The command search: flush, its field row and list run to the edges and it scrolls its own
  // list (UI-52).
  command: "sm:max-w-xl",
} as const;

export type DialogContentProps = Omit<ComponentProps<typeof DialogPrimitive.Content>, "ref"> & {
  size?: keyof typeof sizes;
  /** Opens and closes without motion: for a dialog opened from the keyboard many times a day. */
  instant?: boolean;
  /** The corner close button; off when the dialog draws its own (the command search). */
  closeButton?: boolean;
};

const still = "data-[state=closed]:animate-none data-[state=open]:animate-none";

/** Below `sm` (Tailwind's 40rem) a dialog or an end sheet is a drawer, dragged down to close. */
export const phoneDrawer = () => window.matchMedia("(width < 40rem)").matches;

// A dialog or a sheet opens with the focus on its own frame, not in its first field: a focused
// field brings the phone's keyboard up over a form nobody has read yet, and on any screen a lit
// field reads as a prompt to type. Tab goes on to the first control. A caller that places the
// focus itself (a confirmation's "Cancel") prevents the default first and is left alone.
export function focusFrame(event: Event) {
  if (event.defaultPrevented) {
    return;
  }
  event.preventDefault();
  if (event.currentTarget instanceof HTMLElement) {
    event.currentTarget.focus();
  }
}

// A drawer below `sm`, floating 8 px from the screen's sides and bottom over the backdrop, that
// follows the finger down and closes past a quarter of its height or on a
// flick; centred from `sm`. Both are capped at 90% of the dynamic height (UI-60). The frame never
// scrolls: its body is a scroll area whose bar floats inside the dialog (UI-51), so a long form
// neither shifts the layout nor draws the browser's bar across the rounded edge.
export function DialogContent({
  className,
  children,
  size = "default",
  instant = false,
  closeButton = true,
  onPointerDown,
  onOpenAutoFocus,
  ...props
}: DialogContentProps) {
  const drawer = useDrawerDrag(phoneDrawer);
  return (
    <DialogPrimitive.Portal>
      <DialogOverlay ref={drawer.overlayRef} className={instant ? still : undefined} />
      <DialogPrimitive.Content
        ref={drawer.contentRef}
        onPointerDown={(event) => {
          onPointerDown?.(event);
          drawer.onPointerDown(event);
        }}
        onOpenAutoFocus={(event) => {
          onOpenAutoFocus?.(event);
          // The command search is one field and opens ready to type.
          if (size !== "command") {
            focusFrame(event);
          }
        }}
        data-slot="dialog-content"
        className={cn(
          "fixed z-50 flex max-h-overlay flex-col overflow-hidden rounded-xl border bg-popover text-popover-foreground shadow-overlay outline-none",
          "inset-x-2 bottom-2 sm:inset-0 sm:m-auto sm:h-fit sm:w-full",
          "data-[state=closed]:animate-out data-[state=open]:animate-in",
          "duration-300 ease-drawer max-sm:data-[state=closed]:slide-out-to-bottom max-sm:data-[state=open]:slide-in-from-bottom",
          "sm:duration-200 sm:ease-out sm:data-[state=closed]:fade-out-0 sm:data-[state=closed]:zoom-out-95 sm:data-[state=open]:fade-in-0 sm:data-[state=open]:zoom-in-95",
          sizes[size],
          instant && still,
          className,
        )}
        {...props}
      >
        {size === "command" ? (
          <>
            {children}
            {closeButton ? <OverlayClose /> : null}
          </>
        ) : (
          <ScrollArea className="max-h-[inherit]">
            {/* The close button sits in the scrolled body, so content never slides under it. */}
            <div className="relative flex flex-col gap-4 p-6">
              {children}
              {closeButton ? <OverlayClose /> : null}
            </div>
          </ScrollArea>
        )}
      </DialogPrimitive.Content>
    </DialogPrimitive.Portal>
  );
}

// The close button of dialogs and sheets: a 36 px circle whose centre is on the first line of the
// title beside it, as far from the end edge as from the top one. The title starts 24 px down and
// 24 px in and its `text-lg leading-none` line is 18 px tall, so the button's inset is
// 24 + 18 / 2 − 18 = 15 px on both edges, whatever the title's length. The header keeps its end
// padding clear of it, so a long title wraps before reaching it.
export function OverlayClose() {
  return (
    <DialogPrimitive.Close asChild>
      <IconButton
        label="Close"
        tooltip={false}
        className="absolute end-[calc(--spacing(6)+var(--text-lg)/2-var(--spacing)*4.5)] top-[calc(--spacing(6)+var(--text-lg)/2-var(--spacing)*4.5)] size-9 rounded-full"
      >
        <CloseIcon aria-hidden />
      </IconButton>
    </DialogPrimitive.Close>
  );
}

export function DialogHeader({ className, ...props }: ComponentProps<"div">) {
  return <div className={cn("flex flex-col gap-2 pe-9 text-start", className)} {...props} />;
}

export function DialogTitle({ className, ...props }: ComponentProps<typeof DialogPrimitive.Title>) {
  return (
    <DialogPrimitive.Title
      className={cn("text-lg leading-none font-semibold", className)}
      {...props}
    />
  );
}

export function DialogDescription({
  className,
  ...props
}: ComponentProps<typeof DialogPrimitive.Description>) {
  return (
    <DialogPrimitive.Description
      className={cn("text-sm text-muted-foreground", className)}
      {...props}
    />
  );
}
