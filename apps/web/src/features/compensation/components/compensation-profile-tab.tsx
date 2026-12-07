"use client";

import { useState } from "react";
import { ErrorState } from "@/components/shared/error-state";
import { Tabs } from "@/components/shared/url-tabs";
import { Skeleton } from "@/components/ui/skeleton";
import { TabsContent } from "@/components/ui/tabs";
import {
  useGetMyPay,
  useGetMyPayslipPreview,
  useGetPayStructure,
  useGetPayslipPreview,
} from "@/lib/api/generated/compensation/compensation";
import type { PayStructureResponse, PayslipPreviewResponse } from "@/lib/api/generated/model";
import { useSession } from "@/lib/session/session-provider";
import { PayStructureView } from "./pay-structure-view";
import { PayslipPreviewCard } from "./payslip-preview-card";

const sectionTabs = [
  { value: "structure", label: "Pay structure" },
  { value: "preview", label: "Payslip preview" },
];

type QuerySlice<T> = {
  data: T | undefined;
  isPending: boolean;
  isError: boolean;
  error: unknown;
  refetch: () => Promise<unknown>;
};

function ProfileCompensationContent({
  structure,
  preview,
}: {
  structure: QuerySlice<PayStructureResponse>;
  preview: QuerySlice<PayslipPreviewResponse>;
}) {
  const [section, setSection] = useState("structure");

  return (
    <section aria-labelledby="compensation-tab-heading" className="flex flex-col gap-4">
      <h2 id="compensation-tab-heading" className="text-lg font-semibold">
        Compensation
      </h2>
      <Tabs
        label="Compensation views"
        tabs={sectionTabs}
        value={section}
        onValueChange={setSection}
      >
        <TabsContent value="structure">
          {structure.isPending ? <Skeleton className="h-64 w-full" /> : null}
          {structure.isError ? (
            <ErrorState error={structure.error} onRetry={() => void structure.refetch()} />
          ) : null}
          {structure.data === undefined ? null : <PayStructureView structure={structure.data} />}
        </TabsContent>
        <TabsContent value="preview">
          {preview.isPending ? <Skeleton className="h-64 w-full" /> : null}
          {preview.isError ? (
            <ErrorState error={preview.error} onRetry={() => void preview.refetch()} />
          ) : null}
          {preview.data === undefined ? null : <PayslipPreviewCard preview={preview.data} />}
        </TabsContent>
      </Tabs>
    </section>
  );
}

function SelfCompensationTab() {
  const structure = useGetMyPay();
  const preview = useGetMyPayslipPreview();
  return <ProfileCompensationContent structure={structure} preview={preview} />;
}

function PersonCompensationTab({ employeeId }: { employeeId: string }) {
  const structure = useGetPayStructure(employeeId);
  const preview = useGetPayslipPreview(employeeId);
  return <ProfileCompensationContent structure={structure} preview={preview} />;
}

// The compensation tab of a person's private profile (01-product.md M13, D79). Uses the self
// endpoints for one's own profile (COMP-20) and the pay-structure endpoints for another person
// (COMP-21, requires compensation permission).
export function CompensationProfileTab({ employeeId }: { employeeId: string }) {
  const { user } = useSession();
  return user.employeeId === employeeId ? (
    <SelfCompensationTab />
  ) : (
    <PersonCompensationTab employeeId={employeeId} />
  );
}
