"use client";

import { TransferHorizontalIcon } from "@solar-icons/react/linear/transfer-horizontal";
import { useState } from "react";
import { Page } from "@/components/shared/page";
import { PageHeader } from "@/components/shared/page-header";
import { ThemeToggle } from "@/components/shared/theme-toggle";
import { Button } from "@/components/ui/button";
import { SessionProvider } from "@/lib/session/session-provider";
import { BasicsGallery } from "./gallery-basics";
import { gallerySession } from "./gallery-data";
import { FormsGallery } from "./gallery-forms";
import { RecordsGallery } from "./gallery-records";

// Every shared component in its variants, light or dark and left-to-right or right-to-left
// (10-interface.md section 5, section 8), with invented sample data.
export function ComponentGallery() {
  const [direction, setDirection] = useState<"ltr" | "rtl">("ltr");
  const controls = (
    <>
      <ThemeToggle variant="compact" />
      <Button variant="outline" onClick={() => setDirection(direction === "ltr" ? "rtl" : "ltr")}>
        <TransferHorizontalIcon aria-hidden />
        {direction === "ltr" ? "Right to left" : "Left to right"}
      </Button>
    </>
  );
  return (
    <SessionProvider session={gallerySession}>
      <div dir={direction} className="min-h-dvh bg-background py-6">
        <Page>
          <PageHeader
            title="Components"
            description="The shared interface components."
            actions={controls}
          />
          <BasicsGallery />
          <FormsGallery />
          <RecordsGallery />
        </Page>
      </div>
    </SessionProvider>
  );
}
