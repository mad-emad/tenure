"use client";

import { PrinterIcon } from "@solar-icons/react/linear/printer";
import type { ReactNode } from "react";
import { Button } from "@/components/ui/button";

// A view made to be printed, such as the payslip preview (10-interface.md UI-55, D45): the
// "Print" button, and one sheet that prints without its frame on a single portrait A4 or US
// Letter page. Every other page prints through the global print stylesheet alone.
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
        className="mx-auto flex w-full max-w-3xl flex-col gap-6 rounded-xl bg-card p-6 text-card-foreground md:p-10"
      >
        {children}
      </article>
    </div>
  );
}
