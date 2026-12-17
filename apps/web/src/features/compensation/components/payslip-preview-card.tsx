"use client";

import { DangerTriangleIcon } from "@solar-icons/react/linear/danger-triangle";
import { DocumentTextIcon } from "@solar-icons/react/linear/document-text";
import { InfoCircleIcon } from "@solar-icons/react/linear/info-circle";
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
  note,
  lines,
  emptyText,
  totalLabel,
  totalAmount,
}: {
  title: string;
  note?: string;
  lines: PayLine[];
  emptyText: string;
  totalLabel: string;
  totalAmount: number;
}) {
  return (
    <section className="flex flex-col gap-2">
      <div className="flex flex-col gap-1">
        <h3 className="text-sm font-semibold">{title}</h3>
        {note === undefined ? null : <p className="text-xs text-muted-foreground">{note}</p>}
      </div>
      {lines.length === 0 ? (
        <p className="py-2 text-sm text-muted-foreground">{emptyText}</p>
      ) : (
        <ul className="text-sm">
          {lines.map((line, index) => (
            <li
              // oxlint-disable-next-line react/no-array-index-key -- static lines can share a name
              key={`${index}-${line.name}`}
              className="flex items-baseline justify-between gap-4 py-2"
            >
              <span className="min-w-0 break-words text-muted-foreground">{lineLabel(line)}</span>
              <span className="shrink-0">
                <Money amount={line.amount} />
              </span>
            </li>
          ))}
        </ul>
      )}
      <div className="flex items-baseline justify-between gap-4 border-t pt-3 text-sm font-semibold">
        <span>{totalLabel}</span>
        <Money amount={totalAmount} />
      </div>
    </section>
  );
}

// The sheet's own notes, in one quiet panel: what a preview is (COMP-30) and, in a part month,
// that nothing is prorated (COMP-34).
function PreviewNotes({ partialMonth }: { partialMonth: boolean }) {
  return (
    <div className="flex items-start gap-3 rounded-lg bg-background p-3 text-sm text-muted-foreground md:p-4">
      <InfoCircleIcon aria-hidden className="size-5 shrink-0" />
      <div className="flex flex-col gap-1">
        <p>Preview computed from the current pay structure. This is not a payslip of record.</p>
        {partialMonth ? <p>No proration is applied.</p> : null}
      </div>
    </div>
  );
}

function PreviewFigures({ figures }: { figures: PayslipPreviewResponsePreview }) {
  return (
    <>
      <div className="grid gap-6 md:grid-cols-2 md:gap-10">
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

      <div className="flex flex-col gap-2 rounded-lg bg-background p-4 md:p-6">
        <div className="flex flex-wrap items-baseline justify-between gap-x-4 gap-y-1">
          <span className="text-sm font-medium">Net pay</span>
          <span className="text-2xl font-semibold">
            <Money amount={figures.netPay} />
          </span>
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
        note="Shown for reference; not included in gross or net pay."
        lines={figures.benefits}
        emptyText="No benefits assigned."
        totalLabel="Total benefits"
        totalAmount={figures.totalBenefits}
      />
    </>
  );
}

/**
 * The current month's payslip preview (COMP-30 to COMP-36): computed live from the pay structure,
 * never stored, with a single-page A4 print layout. `printButton` is off where the page's header
 * carries the Print button.
 */
export function PayslipPreviewCard({
  preview,
  printButton = true,
}: {
  preview: PayslipPreviewResponse;
  printButton?: boolean;
}) {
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

  const facts = [
    { label: "Employee", value: employee.name },
    { label: "Employee number", value: employee.employeeNumber },
    { label: "Job title", value: employee.jobTitle === "" ? "—" : employee.jobTitle },
    { label: "Company", value: employee.companyName },
    { label: "Department", value: employee.departmentName ?? "—" },
    { label: "Payment method", value: paymentMethodLabels[figures.paymentMethod] },
  ];

  return (
    <PrintLayout title={`Payslip preview for ${employee.name}, ${monthLabel}`} button={printButton}>
      <div className="flex flex-wrap items-end justify-between gap-2">
        <div className="flex flex-col gap-1">
          <p className="text-xs font-medium text-muted-foreground">{preview.organizationName}</p>
          <h2 className="text-lg font-semibold">Payslip preview</h2>
        </div>
        <p className="text-sm font-medium text-muted-foreground">{monthLabel}</p>
      </div>

      <dl className="grid grid-cols-2 gap-4 border-y py-4 text-sm sm:grid-cols-3 md:py-6">
        {facts.map((fact) => (
          <div key={fact.label} className="flex min-w-0 flex-col gap-1">
            <dt className="text-xs text-muted-foreground">{fact.label}</dt>
            <dd className="font-medium break-words">{fact.value}</dd>
          </div>
        ))}
      </dl>

      <PreviewNotes partialMonth={figures.partialMonth} />
      <PreviewFigures figures={figures} />
    </PrintLayout>
  );
}
