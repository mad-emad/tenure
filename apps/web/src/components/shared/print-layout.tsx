"use client";

import { PrinterIcon } from "@solar-icons/react/linear/printer";
import type { ReactNode } from "react";
import { Button } from "@/components/ui/button";

// A view made to be printed, such as the payslip preview (10-interface.md UI-55, D45): the
// "Print" button, and one sheet that prints without its frame on a single portrait A4 or US
// Letter page. On screen the sheet is a card like any other: it fills its column and has the
// card's own padding, so its edge and its words line up with the cards around it. Every other
// page prints through the global print stylesheet alone.
/** The button that prints the page's sheet; a page with a header puts it among its actions. */
export function PrintButton() {
  return (
    <Button variant="outline" data-print="hide" onClick={() => window.print()}>
      <PrinterIcon aria-hidden />
      Print
    </Button>
  );
}

export function PrintLayout({
  title,
  button = true,
  children,
}: {
  title: string;
  /** Off when the page shows `PrintButton` in its header instead. */
  button?: boolean;
  children: ReactNode;
}) {
  return (
    <div className="flex flex-col gap-4">
      {button ? (
        <div className="flex justify-end" data-print="hide">
          <PrintButton />
        </div>
      ) : null}
      <article
        aria-label={title}
        data-print="sheet"
        className="flex w-full min-w-0 flex-col gap-4 rounded-xl bg-card p-4 text-card-foreground md:gap-6 md:p-6"
      >
        {children}
      </article>
    </div>
  );
}
