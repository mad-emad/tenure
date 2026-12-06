"use client";

import { XIcon } from "lucide-react";
import { Dialog as SheetPrimitive } from "radix-ui";
import type { ComponentProps } from "react";
import { cn } from "@/lib/utils";
import { DialogOverlay } from "./dialog";
import { IconButton } from "./icon-button";

export const Sheet = SheetPrimitive.Root;
/** @public */
export const SheetTrigger = SheetPrimitive.Trigger;
/** @public */
export const SheetClose = SheetPrimitive.Close;

// Sides are logical: `start` and `end` follow the document direction (UI-66).
const sides = {
  end: "inset-y-0 end-0 h-dvh w-full border-s sm:max-w-md data-[state=closed]:slide-out-to-end data-[state=open]:slide-in-from-end",
  start:
    "inset-y-0 start-0 h-dvh w-full border-e sm:max-w-md data-[state=closed]:slide-out-to-start data-[state=open]:slide-in-from-start",
  bottom:
    "inset-x-0 bottom-0 max-h-[90dvh] rounded-t-lg border-t data-[state=closed]:slide-out-to-bottom data-[state=open]:slide-in-from-bottom",
} as const;

export type SheetContentProps = ComponentProps<typeof SheetPrimitive.Content> & {
  side?: keyof typeof sides;
  showClose?: boolean;
};

export function SheetContent({
  className,
  children,
  side = "end",
  showClose = true,
  ...props
}: SheetContentProps) {
  return (
    <SheetPrimitive.Portal>
      <DialogOverlay />
      <SheetPrimitive.Content
        data-slot="sheet-content"
        className={cn(
          "fixed z-50 flex flex-col gap-4 overflow-y-auto bg-popover text-popover-foreground shadow-overlay outline-none",
          "duration-200 ease-out data-[state=closed]:animate-out data-[state=open]:animate-in",
          sides[side],
          className,
        )}
        {...props}
      >
        {children}
        {showClose ? (
          <SheetPrimitive.Close asChild>
            <IconButton label="Close" size="xs" tooltip={false} className="absolute end-4 top-4">
              <XIcon aria-hidden />
            </IconButton>
          </SheetPrimitive.Close>
        ) : null}
      </SheetPrimitive.Content>
    </SheetPrimitive.Portal>
  );
}

export function SheetHeader({ className, ...props }: ComponentProps<"div">) {
  return <div className={cn("flex flex-col gap-2 p-6 pe-14", className)} {...props} />;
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
