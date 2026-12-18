"use client";

import type { Icon as SolarIcon } from "@solar-icons/react/lib/types";
import { BillListIcon } from "@solar-icons/react/linear/bill-list";
import { ChecklistIcon } from "@solar-icons/react/linear/checklist";
import { ClockCircleIcon } from "@solar-icons/react/linear/clock-circle";
import { DocumentTextIcon } from "@solar-icons/react/linear/document-text";
import { LogoutIcon } from "@solar-icons/react/linear/logout";
import { SuitcaseIcon } from "@solar-icons/react/linear/suitcase";
import { WalletMoneyIcon } from "@solar-icons/react/linear/wallet-money";
import { DataTable, type DataTableColumn } from "@/components/shared/data-table/data-table";
import { useTableState } from "@/components/shared/data-table/use-table-state";
import { DateText, Money } from "@/components/shared/format";
import { Page } from "@/components/shared/page";
import { PageHeader } from "@/components/shared/page-header";
import { UserCell } from "@/components/shared/user-cell";
import { useListTeamWaiting } from "@/lib/api/generated/dashboard/dashboard";
import type { ListTeamWaitingItem, RequestKind, RequestSummary } from "@/lib/api/generated/model";
import { requestHref, requestKindText } from "../dashboard-display";

function When({ request }: { request: RequestSummary }) {
  if (request.amount !== null) {
    return <Money amount={request.amount} />;
  }
  if (request.startDate === null) {
    return null;
  }
  if (request.endDate === null || request.endDate === request.startDate) {
    return <DateText value={request.startDate} />;
  }
  return <DateText value={request.startDate} show="range" end={request.endDate} />;
}

const kindIcons: Record<RequestKind, SolarIcon> = {
  leaveRequest: SuitcaseIcon,
  attendanceCorrection: ClockCircleIcon,
  expenseRequest: BillListIcon,
  loan: WalletMoneyIcon,
  resignation: LogoutIcon,
  employeeDocument: DocumentTextIcon,
};

// What is asked comes first: the kind's mark, the request's own words and its kind under them.
function RequestCell({ request }: { request: RequestSummary }) {
  const Icon = kindIcons[request.kind];
  return (
    <span className="flex min-w-0 items-center gap-3">
      <span className="flex size-9 shrink-0 items-center justify-center rounded-lg bg-muted text-muted-foreground">
        <Icon aria-hidden className="size-5" />
      </span>
      <span className="flex min-w-0 flex-col">
        <span className="font-medium break-words">{request.title}</span>
        <span className="text-xs font-normal text-muted-foreground">
          {requestKindText(request.kind)}
        </span>
      </span>
    </span>
  );
}

const columns: DataTableColumn<ListTeamWaitingItem>[] = [
  { id: "request", header: "Request", cell: (row) => <RequestCell request={row.request} /> },
  {
    id: "name",
    header: "From",
    sortKey: "name",
    cell: (row) => (
      <UserCell
        size="sm"
        className="inline-flex"
        person={{ displayName: row.employee.name, pictureUrl: row.employee.pictureUrl }}
      />
    ),
    note: (row) =>
      row.employmentEndsOn === null ? null : (
        <>
          {row.employee.name}'s employment ends on <DateText value={row.employmentEndsOn} />
        </>
      ),
  },
  {
    id: "when",
    header: "Dates or amount",
    cell: (row) => (
      <span className="font-medium tabular-nums">
        <When request={row.request} />
      </span>
    ),
  },
  {
    id: "submittedAt",
    header: "Sent",
    sortKey: "submittedAt",
    card: "badge",
    cell: (row) => (
      <span className="text-sm text-muted-foreground">
        <DateText value={row.request.submittedAt} show="relative" />
      </span>
    ),
  },
];

// Waiting for you (DASH-32): the direct reports' waiting leave requests, attendance corrections
// and expense requests, oldest first; each opens the request, where it is approved or rejected.
export function TeamApprovalsPage() {
  const table = useTableState({ defaultSort: "submittedAt" });
  const waiting = useListTeamWaiting(table.params);
  return (
    <Page>
      <PageHeader
        title="Approvals"
        description="Requests from your team that wait for your decision, the oldest first."
      />
      <DataTable
        columns={columns}
        query={waiting}
        table={table}
        searchLabel="Search requests"
        emptyState={{ icon: ChecklistIcon, title: "Nothing is waiting for you." }}
        getRowId={(row) => row.request.id}
        rowName={(row) => `${row.employee.name}: ${row.request.title}`}
        rowHref={(row) => requestHref(row.request.kind, row.request.id)}
      />
    </Page>
  );
}
