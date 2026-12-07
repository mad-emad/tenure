"use client";

import { ErrorState } from "@/components/shared/error-state";
import { Page } from "@/components/shared/page";
import { PageHeader } from "@/components/shared/page-header";
import { PageSkeleton } from "@/components/shared/skeletons";
import { Tabs, useTabParam } from "@/components/shared/url-tabs";
import { TabsContent } from "@/components/ui/tabs";
import { useGetMyPay, useGetMyPayslipPreview } from "@/lib/api/generated/compensation/compensation";
import { PayStructureView } from "./pay-structure-view";
import { PayslipPreviewCard } from "./payslip-preview-card";

const viewTabs = [
  { value: "preview", label: "Payslip preview" },
  { value: "structure", label: "Pay structure" },
];

// The signed-in person's own pay and current month's payslip preview (COMP-20, COMP-30 to COMP-37).
export function MyPayPage() {
  const [view, setView] = useTabParam("view", "preview");
  const preview = useGetMyPayslipPreview();
  const structure = useGetMyPay();

  if (preview.isPending || structure.isPending) {
    return <PageSkeleton />;
  }
  if (preview.isError) {
    return (
      <Page>
        <PageHeader title="My pay" />
        <ErrorState variant="page" error={preview.error} onRetry={() => void preview.refetch()} />
      </Page>
    );
  }
  if (structure.isError) {
    return (
      <Page>
        <PageHeader title="My pay" />
        <ErrorState
          variant="page"
          error={structure.error}
          onRetry={() => void structure.refetch()}
        />
      </Page>
    );
  }

  return (
    <Page>
      <div data-print="hide">
        <PageHeader
          title="My pay"
          description="Your current pay structure and this month's payslip preview."
        />
      </div>
      <Tabs label="Pay views" tabs={viewTabs} value={view} onValueChange={setView}>
        <TabsContent value="preview">
          <PayslipPreviewCard preview={preview.data} />
        </TabsContent>
        <TabsContent value="structure">
          <PayStructureView structure={structure.data} />
        </TabsContent>
      </Tabs>
    </Page>
  );
}
