"use client";

import type { ReactNode } from "react";
import { Dialog, DialogContent, DialogDescription, DialogHeader, DialogTitle } from "./dialog";
import { Sheet, SheetBody, SheetContent, SheetDescription, SheetHeader, SheetTitle } from "./sheet";
import { useIsMobile } from "./use-is-mobile";

export type ResponsiveDialogProps = {
  open: boolean;
  onOpenChange: (open: boolean) => void;
  title: ReactNode;
  description?: ReactNode;
  /** The actions at the foot: Cancel before the main action, like `FormActions` (UI-47). */
  footer?: ReactNode;
  children: ReactNode;
};

/** Where the foot's buttons sit: stacked, main action first, below `sm`; in a row at the end from `sm`. */
const dialogFooterClasses =
  "flex flex-col-reverse gap-2 sm:flex-row sm:items-center sm:justify-end";

// One component for a short read or a short task that opens over the page: a centred dialog from
// `md`, and on phones a bottom sheet that rises from the thumb's edge (UI-16, UI-45). Same title,
// content and foot in both, so a feature writes it once.
export function ResponsiveDialog({
  open,
  onOpenChange,
  title,
  description,
  footer,
  children,
}: ResponsiveDialogProps) {
  const phone = useIsMobile();
  const foot = footer === undefined ? null : <div className={dialogFooterClasses}>{footer}</div>;
  if (phone) {
    return (
      <Sheet open={open} onOpenChange={onOpenChange}>
        <SheetContent side="bottom" data-slot="responsive-dialog">
          <SheetHeader>
            <SheetTitle>{title}</SheetTitle>
            {description === undefined ? null : <SheetDescription>{description}</SheetDescription>}
          </SheetHeader>
          <SheetBody>
            {children}
            {foot}
          </SheetBody>
        </SheetContent>
      </Sheet>
    );
  }
  return (
    <Dialog open={open} onOpenChange={onOpenChange}>
      <DialogContent size="sm" data-slot="responsive-dialog">
        <DialogHeader>
          <DialogTitle>{title}</DialogTitle>
          {description === undefined ? null : <DialogDescription>{description}</DialogDescription>}
        </DialogHeader>
        {children}
        {foot}
      </DialogContent>
    </Dialog>
  );
}
