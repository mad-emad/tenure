"use client";

import { ErrorState } from "@/components/shared/error-state";
import { Money } from "@/components/shared/format";
import { Page } from "@/components/shared/page";
import { PageHeader } from "@/components/shared/page-header";
import { PrintButton } from "@/components/shared/print-layout";
import { CardSection, RowList, SectionCard, rowClasses } from "@/components/shared/section-card";
import { PageSkeleton } from "@/components/shared/skeletons";
import { Card } from "@/components/ui/card";
import { useGetMyPay, useGetMyPayslipPreview } from "@/lib/api/generated/compensation/compensation";
import type {
  PayStructureResponse,
  PayStructureResponseAssignment,
  PayslipPreviewResponsePreview,
} from "@/lib/api/generated/model";
import {
  componentKindLabels,
  formatMonthYear,
  formatPercentage,
  paymentMethodLabels,
} from "../labels";
import { PayslipPreviewCard } from "./payslip-preview-card";

/** The share of gross pay that is taken home, as a bar's width; none when there is no gross. */
function netShare(figures: PayslipPreviewResponsePreview): string {
  if (figures.grossPay <= 0) {
    return "0%";
  }
  const share = Math.min(1, Math.max(0, figures.netPay / figures.grossPay));
  return `${String(Math.round(share * 100))}%`;
}

// What the month comes to, before the sheet that explains it: the net pay, and under it how much
// of the gross it is, as a bar and as the two figures the bar is drawn from.
function NetPayCard({ month, figures }: { month: string; figures: PayslipPreviewResponsePreview }) {
  return (
    <Card data-print="hide" className="gap-6 xl:col-start-3 xl:row-start-1">
      <div className="flex flex-col gap-1">
        <h2 className="text-sm font-normal text-muted-foreground">Net pay, {month}</h2>
        <p className="text-3xl font-semibold">
          <Money amount={figures.netPay} />
        </p>
      </div>
      <div className="flex flex-col gap-3">
        <div aria-hidden className="h-2 overflow-hidden rounded-full bg-muted">
          <div className="h-full rounded-full bg-primary" style={{ width: netShare(figures) }} />
        </div>
        <RowList as="dl" label="How net pay is reached">
          <div className={rowClasses}>
            <dt className="text-muted-foreground">Gross pay</dt>
            <dd>
              <Money amount={figures.grossPay} />
            </dd>
          </div>
          <div className={rowClasses}>
            <dt className="text-muted-foreground">Deductions</dt>
            <dd>
              <Money amount={figures.totalDeductions} />
            </dd>
          </div>
        </RowList>
      </div>
    </Card>
  );
}

function calculationText(assignment: PayStructureResponseAssignment): string {
  const kind = componentKindLabels[assignment.kind];
  if (assignment.calculation === "percentage" && assignment.percentage !== null) {
    return `${kind}, ${formatPercentage(assignment.percentage)} of basic`;
  }
  return `${kind}, flat`;
}

// The viewer's own pay structure (COMP-20), read-only: the base pay and each salary component
// with how it is worked out. Editing it is an Admin's, on the person's profile.
function StructureCard({ structure }: { structure: PayStructureResponse }) {
  return (
    <SectionCard title="Pay structure">
      <RowList as="dl" label="Base pay">
        <div className={rowClasses}>
          <dt className="text-muted-foreground">Monthly basic salary</dt>
          <dd>
            <Money amount={structure.basicSalary} />
          </dd>
        </div>
        <div className={rowClasses}>
          <dt className="text-muted-foreground">Payment method</dt>
          <dd>{paymentMethodLabels[structure.paymentMethod]}</dd>
        </div>
      </RowList>
      {structure.components.length === 0 ? null : (
        <CardSection label="Salary components">
          <RowList>
            {structure.components.map((item) => (
              <li key={item.id} className={rowClasses}>
                <span className="flex min-w-0 flex-col">
                  <span className="break-words">{item.name}</span>
                  <span className="text-xs text-muted-foreground">
                    {calculationText(item)}
                    {item.isActive ? null : " (switched off)"}
                  </span>
                </span>
                <span className="shrink-0">
                  <Money amount={item.lineAmount} />
                </span>
              </li>
            ))}
          </RowList>
        </CardSection>
      )}
    </SectionCard>
  );
}

// The signed-in person's own pay and current month's payslip preview (COMP-20, COMP-30 to
// COMP-37) on one page: the sheet in the main column, and beside it what it comes to and the
// structure it is computed from. On a phone the net pay comes first, then the sheet.
export function MyPayPage() {
  const preview = useGetMyPayslipPreview();
  const structure = useGetMyPay();

  if (preview.isPending || structure.isPending) {
    return <PageSkeleton />;
  }
  if (preview.isError || structure.isError) {
    const failed = preview.isError ? preview : structure;
    return (
      <Page>
        <PageHeader title="My pay" />
        <ErrorState variant="page" error={failed.error} onRetry={() => void failed.refetch()} />
      </Page>
    );
  }

  const { figures } = preview.data;
  const month = formatMonthYear(preview.data.month);
  return (
    <Page>
      <div data-print="hide">
        <PageHeader
          title="My pay"
          description={month}
          actions={figures === null ? undefined : <PrintButton />}
        />
      </div>
      <div className="grid grid-cols-1 gap-4 xl:grid-cols-3 xl:grid-rows-[auto_1fr]">
        {figures === null ? null : <NetPayCard month={month} figures={figures} />}
        <div className="min-w-0 xl:col-span-2 xl:col-start-1 xl:row-span-2 xl:row-start-1">
          <PayslipPreviewCard preview={preview.data} printButton={false} />
        </div>
        <div data-print="hide" className="min-w-0 self-start xl:col-start-3 xl:row-start-2">
          <StructureCard structure={structure.data} />
        </div>
      </div>
    </Page>
  );
}
