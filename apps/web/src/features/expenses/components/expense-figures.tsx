"use client";

import { FigureStrip } from "@/components/shared/figure-strip";
import { Money } from "@/components/shared/format";
import { useListMyExpenseRequests } from "@/lib/api/generated/expenses/expenses";
import { ExpenseRequestStatus } from "@/lib/api/generated/model";

type Status = (typeof ExpenseRequestStatus)[keyof typeof ExpenseRequestStatus];

// Each figure reads one page of that status: its count is the list's own total, and the money
// beside it shows only when the page holds every request, so the sum is never a part of one.
const pageSize = 50;

const shown: { status: Status; label: string }[] = [
  { status: ExpenseRequestStatus.waiting, label: "Waiting for approval" },
  { status: ExpenseRequestStatus.approved, label: "Approved, awaiting payment" },
  { status: ExpenseRequestStatus.paid, label: "Paid" },
];

function useFigure(status: Status) {
  const { data } = useListMyExpenseRequests({ status, page: 1, pageSize });
  if (data === undefined) {
    return {};
  }
  const whole = data.total > 0 && data.total <= data.items.length;
  return {
    value: data.total,
    note: whole ? (
      <Money amount={data.items.reduce((sum, item) => sum + item.total, 0)} />
    ) : undefined,
  };
}

/** Where the viewer's own requests stand; a figure narrows the list under it to that status. */
export function ExpenseFigures({
  status,
  onStatus,
}: {
  status: string;
  onStatus: (status: string | null) => void;
}) {
  const figures = [
    useFigure(ExpenseRequestStatus.waiting),
    useFigure(ExpenseRequestStatus.approved),
    useFigure(ExpenseRequestStatus.paid),
  ];
  return (
    <FigureStrip
      label="My expense requests by status"
      figures={shown.map((entry, index) => ({
        ...figures[index],
        label: entry.label,
        pressed: status === entry.status,
        onPress: () => onStatus(status === entry.status ? null : entry.status),
      }))}
    />
  );
}
