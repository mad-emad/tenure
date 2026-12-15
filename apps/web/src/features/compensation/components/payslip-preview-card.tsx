"use client";

import { DocumentTextIcon } from "@solar-icons/react/linear/document-text";
import { DangerTriangleIcon } from "@solar-icons/react/linear/danger-triangle";
import { InfoCircleIcon } from "@solar-icons/react/linear/info-circle";
import { DetailList } from "@/components/shared/detail-list";
import { EmptyState } from "@/components/shared/empty-state";
import { Money } from "@/components/shared/format";
import { PrintLayout } from "@/components/shared/print-layout";
import { Card } from "@/components/ui/card";
import type {
  PayLine,
  PayslipPreviewResponse,
  PayslipPreviewResponsePreview,
} from "@/lib/api/generated/model";
import { formatDate } from "@/lib/format";
import { formatMonthYear, formatPercentage, paymentMethodLabels } from "../labels";

function lineLabel(line: PayLine): string {
  return line.percentage === null
    ? line.name
    : `${line.name} (${formatPercentage(line.percentage)})`;
}

function LinesSection({
  title,
  subtitle,
  lines,
  emptyText,
  totalLabel,
  totalAmount,
}: {
  title: string;
  subtitle?: string;
  lines: PayLine[];
  emptyText: string;
  totalLabel: string;
  totalAmount: number;
}) {
  return (
    <section className="flex flex-col gap-2">
      <div className="flex flex-wrap items-baseline justify-between gap-2 border-b pb-2">
        <h3 className="text-sm font-semibold">{title}</h3>
        {subtitle === undefined ? null : (
          <span className="text-xs text-muted-foreground">{subtitle}</span>
        )}
      </div>
      {lines.length === 0 ? (
        <p className="py-1 text-sm text-muted-foreground">{emptyText}</p>
      ) : (
        <ul className="divide-y text-sm">
          {lines.map((line, index) => (
            <li
              // oxlint-disable-next-line react/no-array-index-key -- static lines can share a name
              key={`${index}-${line.name}`}
              className="flex items-center justify-between gap-4 py-2"
            >
              <span className="min-w-0 break-words">{lineLabel(line)}</span>
              <span className="shrink-0">
                <Money amount={line.amount} />
              </span>
            </li>
          ))}
        </ul>
      )}
      <div className="flex items-center justify-between gap-4 border-t pt-2 text-sm font-semibold">
        <span>{totalLabel}</span>
        <Money amount={totalAmount} />
      </div>
    </section>
  );
}

function PreviewFigures({ figures }: { figures: PayslipPreviewResponsePreview }) {
  return (
    <div className="flex flex-col gap-6">
      {figures.partialMonth ? (
        <p className="rounded-md border border-info-line bg-info-subtle px-3 py-2 text-sm text-info-foreground">
          No proration is applied.
        </p>
      ) : null}

      <div className="grid gap-6 md:grid-cols-2">
        <LinesSection
          title="Earnings"
          lines={figures.earnings}
          emptyText="No earnings."
          totalLabel="Gross pay"
          totalAmount={figures.grossPay}
        />
        <LinesSection
          title="Deductions"
          lines={figures.deductions}
          emptyText="No deductions."
          totalLabel="Total deductions"
          totalAmount={figures.totalDeductions}
        />
      </div>

      <div className="flex flex-col gap-2 rounded-lg border bg-muted/40 p-4">
        <div className="flex items-center justify-between gap-4 text-base font-semibold">
          <span>Net pay</span>
          <Money amount={figures.netPay} />
        </div>
        {figures.deductionsExceedGross ? (
          <output className="flex items-center gap-2 text-sm text-warning-foreground">
            <DangerTriangleIcon aria-hidden className="size-4 shrink-0" />
            Deductions exceed gross pay.
          </output>
        ) : null}
      </div>

      <LinesSection
        title="Benefits"
        subtitle="Shown for reference; not included in gross or net pay."
        lines={figures.benefits}
        emptyText="No benefits assigned."
        totalLabel="Total benefits"
        totalAmount={figures.totalBenefits}
      />
    </div>
  );
}

/**
 * The current month's payslip preview (COMP-30 to COMP-36): computed live from the pay structure,
 * never stored, with a single-page A4 print layout.
 */
export function PayslipPreviewCard({ preview }: { preview: PayslipPreviewResponse }) {
  const monthLabel = formatMonthYear(preview.month);
  const { employee, figures } = preview;

  if (figures === null) {
    const endedOn =
      preview.employmentEndedOn === null ? "" : formatDate(preview.employmentEndedOn, "UTC");
    return (
      <Card>
        <EmptyState icon={DocumentTextIcon} title={`No preview: employment ended on ${endedOn}.`} />
      </Card>
    );
  }

  const rows = [
    { label: "Employee", value: employee.name },
    { label: "Employee number", value: employee.employeeNumber },
    { label: "Job title", value: employee.jobTitle === "" ? "—" : employee.jobTitle },
    { label: "Company", value: employee.companyName },
    { label: "Department", value: employee.departmentName ?? "—" },
    { label: "Payment method", value: paymentMethodLabels[figures.paymentMethod] },
  ];

  return (
    <PrintLayout title={`Payslip preview for ${employee.name}, ${monthLabel}`}>
      <div className="flex flex-wrap items-baseline justify-between gap-2 border-b pb-4">
        <div>
          <p className="text-xs font-medium tracking-wide text-muted-foreground">
            {preview.organizationName}
          </p>
          <h2 className="text-lg font-semibold">Payslip preview</h2>
        </div>
        <p className="text-sm font-medium text-muted-foreground">{monthLabel}</p>
      </div>

      <div className="flex items-start gap-2 rounded-md border border-neutral-line bg-neutral-subtle px-3 py-2 text-sm text-neutral-foreground">
        <InfoCircleIcon aria-hidden className="mt-0.5 size-4 shrink-0" />
        <p>Preview computed from the current pay structure. This is not a payslip of record.</p>
      </div>

      <DetailList rows={rows} />
      <PreviewFigures figures={figures} />
    </PrintLayout>
  );
}
