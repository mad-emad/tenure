"use client";

import { AddCircleIcon } from "@solar-icons/react/linear/add-circle";
import { DocumentTextIcon } from "@solar-icons/react/linear/document-text";
import Link from "next/link";
import { useState } from "react";
import { ConfirmDialog } from "@/components/shared/confirm-dialog";
import { DataTable, type DataTableColumn } from "@/components/shared/data-table/data-table";
import { useTableState } from "@/components/shared/data-table/use-table-state";
import { DateText, Duration } from "@/components/shared/format";
import { notify } from "@/components/shared/notify";
import { Page } from "@/components/shared/page";
import { PageHeader } from "@/components/shared/page-header";
import { RouteTabs } from "@/components/shared/route-tabs";
import { TagDot } from "@/components/shared/tag-dot";
import { Button } from "@/components/ui/button";
import { useDeleteLeavePolicy, useListLeavePolicies } from "@/lib/api/generated/leave/leave";
import type { ListLeavePoliciesItem } from "@/lib/api/generated/model";
import { problemMessage } from "@/lib/api/problem";
import { routes } from "@/lib/routes";
import { useInvalidateLeave } from "../hooks/use-invalidate-leave";

const audienceLabels: Record<ListLeavePoliciesItem["audienceScope"], string> = {
  everyone: "Everyone",
  company: "Companies",
  department: "Departments",
  employees: "Named people",
};

const columns: DataTableColumn<ListLeavePoliciesItem>[] = [
  {
    id: "name",
    header: "Policy",
    sortKey: "name",
    cell: (p) => (
      <span className="flex items-center gap-2">
        <TagDot color={p.color} /> <span className="min-w-0 break-words">{p.name}</span>
      </span>
    ),
  },
  { id: "type", header: "Type", cell: (p) => (p.type === "paid" ? "Paid" : "Unpaid") },
  {
    id: "entitlement",
    header: "Annual entitlement",
    align: "end",
    cell: (p) => (p.entitlementDays === null ? "—" : <Duration days={p.entitlementDays} />),
  },
  {
    id: "accrual",
    header: "Accrual",
    cell: (p) =>
      p.accrualFrequency === "monthly"
        ? "Monthly"
        : p.accrualFrequency === "yearly"
          ? "Yearly"
          : "—",
  },
  {
    id: "audience",
    header: "Audience",
    cell: (p) =>
      p.audienceScope === "everyone"
        ? audienceLabels.everyone
        : `${audienceLabels[p.audienceScope]} (${p.audienceCount})`,
  },
  {
    id: "from",
    header: "Valid from",
    sortKey: "validFrom",
    cell: (p) => <DateText value={p.validFrom} />,
  },
  {
    id: "until",
    header: "Valid until",
    hideable: true,
    cell: (p) => (p.validUntil ? <DateText value={p.validUntil} /> : "—"),
  },
];

export function LeavePoliciesPage() {
  const table = useTableState({ defaultSort: "name" });
  const policies = useListLeavePolicies(table.params);
  const remove = useDeleteLeavePolicy();
  const invalidate = useInvalidateLeave();
  const [deleting, setDeleting] = useState<ListLeavePoliciesItem | null>(null);
  return (
    <Page>
      <PageHeader
        title="Leave policies"
        tabs={<RouteTabs of={routes.admin.leave} />}
        actions={
          <Button asChild>
            <Link href={routes.admin.leavePolicyNew}>
              <AddCircleIcon aria-hidden />
              Add policy
            </Link>
          </Button>
        }
      />
      <DataTable
        columns={columns}
        query={policies}
        table={table}
        searchLabel="Search policies"
        rowName={(row) => row.name}
        rowHref={(row) => routes.admin.leavePolicyEdit(row.id)}
        rowActions={(row) => [
          { label: "Delete policy", destructive: true, onSelect: () => setDeleting(row) },
        ]}
        emptyState={{ icon: DocumentTextIcon, title: "No leave policies yet." }}
      />
      {deleting && (
        <ConfirmDialog
          open
          title="Delete leave policy?"
          description="A policy with requests or adjustments stays on record. Set a valid-until date to retire it."
          onOpenChange={(open) => {
            if (!open) {
              remove.reset();
              setDeleting(null);
            }
          }}
          variant="typed"
          recordName={deleting.name}
          confirmLabel="Delete policy"
          pending={remove.isPending}
          error={remove.isError ? problemMessage(remove.error, "leave policy") : undefined}
          onConfirm={async () => {
            await remove.mutateAsync({ id: deleting.id });
            await invalidate();
            notify.success("Leave policy deleted.");
          }}
        />
      )}
    </Page>
  );
}
