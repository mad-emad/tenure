"use client";

import { UserRoundedIcon } from "@solar-icons/react/linear/user-rounded";
import Link from "next/link";
import { useState } from "react";
import { ErrorState } from "@/components/shared/error-state";
import { Tabs } from "@/components/shared/url-tabs";
import { Button } from "@/components/ui/button";
import {
  Sheet,
  SheetBody,
  SheetContent,
  SheetDescription,
  SheetHeader,
  SheetTitle,
} from "@/components/ui/sheet";
import { Skeleton } from "@/components/ui/skeleton";
import { TabsContent } from "@/components/ui/tabs";
import {
  useGetPayStructure,
  useGetPayslipPreview,
} from "@/lib/api/generated/compensation/compensation";
import { routes } from "@/lib/routes";
import { PayStructureView } from "./pay-structure-view";
import { PayslipPreviewCard } from "./payslip-preview-card";

const sheetTabs = [
  { value: "structure", label: "Pay structure" },
  { value: "preview", label: "Payslip preview" },
];

type PayStructureSheetProps = {
  employeeId: string;
  onClose: () => void;
};

/** Drill-down sheet from the Compensation list: edits a person's pay and previews the change at once. */
export function PayStructureSheet({ employeeId, onClose }: PayStructureSheetProps) {
  const [tab, setTab] = useState("structure");
  const structure = useGetPayStructure(employeeId);
  const preview = useGetPayslipPreview(employeeId);

  return (
    <Sheet open onOpenChange={(open) => (open ? undefined : onClose())}>
      <SheetContent className="w-full sm:max-w-3xl">
        <SheetHeader>
          <div className="flex flex-wrap items-center justify-between gap-2 pe-8">
            <div className="flex flex-col gap-1">
              <SheetTitle>{structure.data?.employee.name ?? "Pay structure"}</SheetTitle>
              <SheetDescription>
                {structure.data?.employee.employeeNumber ?? "Compensation"}
              </SheetDescription>
            </div>
            <Button variant="outline" asChild>
              <Link href={routes.person(employeeId)}>
                <UserRoundedIcon aria-hidden />
                Open profile
              </Link>
            </Button>
          </div>
        </SheetHeader>
        <SheetBody>
          <Tabs label="Compensation sections" tabs={sheetTabs} value={tab} onValueChange={setTab}>
            <TabsContent value="structure">
              {structure.isPending ? <Skeleton className="h-64 w-full" /> : null}
              {structure.isError ? (
                <ErrorState error={structure.error} onRetry={() => void structure.refetch()} />
              ) : null}
              {structure.data === undefined ? null : (
                <PayStructureView structure={structure.data} />
              )}
            </TabsContent>
            <TabsContent value="preview">
              {preview.isPending ? <Skeleton className="h-64 w-full" /> : null}
              {preview.isError ? (
                <ErrorState error={preview.error} onRetry={() => void preview.refetch()} />
              ) : null}
              {preview.data === undefined ? null : <PayslipPreviewCard preview={preview.data} />}
            </TabsContent>
          </Tabs>
        </SheetBody>
      </SheetContent>
    </Sheet>
  );
}
