"use client";

import { ChecklistIcon } from "@solar-icons/react/linear/checklist";
import { DataTable, type DataTableColumn } from "@/components/shared/data-table/data-table";
import { useTableState } from "@/components/shared/data-table/use-table-state";
import { DateText, Money } from "@/components/shared/format";
import { Page } from "@/components/shared/page";
import { PageHeader } from "@/components/shared/page-header";
import { UserCell } from "@/components/shared/user-cell";
import { useListTeamWaiting } from "@/lib/api/generated/dashboard/dashboard";
import type { ListTeamWaitingItem, RequestSummary } from "@/lib/api/generated/model";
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

const columns: DataTableColumn<ListTeamWaitingItem>[] = [
  {
    id: "name",
    header: "Person",
    sortKey: "name",
    cell: (row) => (
      <span className="flex flex-col gap-1">
        <UserCell
          person={{
            displayName: row.employee.name,
            pictureUrl: row.employee.pictureUrl,
            secondary: row.employee.jobTitle,
          }}
        />
        {row.employmentEndsOn === null ? null : (
          <span className="text-xs text-muted-foreground">
            Employment ends on <DateText value={row.employmentEndsOn} />
          </span>
        )}
      </span>
    ),
  },
  {
    id: "request",
    header: "Request",
    cell: (row) => (
      <span className="flex min-w-0 flex-col">
        <span className="font-medium break-words">{row.request.title}</span>
        <span className="text-xs text-muted-foreground">{requestKindText(row.request.kind)}</span>
      </span>
    ),
  },
  { id: "when", header: "Dates or amount", cell: (row) => <When request={row.request} /> },
  {
    id: "submittedAt",
    header: "Sent",
    sortKey: "submittedAt",
    cell: (row) => <DateText value={row.request.submittedAt} show="relative" />,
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
        description="Your direct reports' requests waiting for your decision, oldest first."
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
