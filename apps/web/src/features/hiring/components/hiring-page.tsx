"use client";
import { AddCircleIcon } from "@solar-icons/react/linear/add-circle";
import { CaseRoundIcon } from "@solar-icons/react/linear/case-round";
import { useState } from "react";
import { Page } from "@/components/shared/page";
import { PageHeader } from "@/components/shared/page-header";
import { DateText } from "@/components/shared/format";
import { DataTable, type DataTableColumn } from "@/components/shared/data-table/data-table";
import { SelectFilter } from "@/components/shared/data-table/select-filter";
import { useTableState } from "@/components/shared/data-table/use-table-state";
import { Button } from "@/components/ui/button";
import { useListCandidates } from "@/lib/api/generated/hiring/hiring";
import { CandidateStage, type ListCandidatesItem } from "@/lib/api/generated/model";
import { useListDepartmentOptions } from "@/lib/api/generated/organization/organization";
import { routes } from "@/lib/routes";
import { label, options } from "../schemas";
import { CandidateForm } from "./candidate-form";

const columns: DataTableColumn<ListCandidatesItem>[] = [
  { id: "name", header: "Candidate", sortKey: "name", cell: (item) => item.name },
  { id: "stage", header: "Stage", card: "badge", cell: (item) => label(item.stage) },
  { id: "jobTitle", header: "Job title", cell: (item) => item.jobTitle },
  { id: "department", header: "Department", cell: (item) => item.department?.name ?? "—" },
  { id: "email", header: "Email", cell: (item) => item.email },
  {
    id: "updatedAt",
    header: "Updated",
    sortKey: "updatedAt",
    cell: (item) => <DateText value={item.updatedAt} show="dateTime" />,
  },
];
export function HiringPage() {
  const [creating, setCreating] = useState(false);
  const table = useTableState({
    defaultSort: "-updatedAt",
    filters: { stage: {}, departmentId: {} },
  });
  const departments = useListDepartmentOptions();
  const stage = Object.values(CandidateStage).find((value) => value === table.filters["stage"]);
  const departmentId = table.filters["departmentId"];
  const query = useListCandidates({ ...table.params, stage });
  return (
    <Page>
      <PageHeader
        title="Hiring"
        actions={
          <Button onClick={() => setCreating(true)}>
            <AddCircleIcon aria-hidden />
            Add candidate
          </Button>
        }
      />
      <DataTable
        table={table}
        columns={columns}
        query={query}
        rowHref={(item) => routes.admin.candidate(item.id)}
        searchLabel="Search candidates by name or email"
        emptyState={{
          icon: CaseRoundIcon,
          title: "No candidates yet.",
          action: (
            <Button onClick={() => setCreating(true)}>
              <AddCircleIcon aria-hidden />
              Add candidate
            </Button>
          ),
        }}
        filters={
          <div className="grid gap-3 sm:grid-cols-2">
            <SelectFilter
              label="Stage"
              allLabel="All stages"
              options={options(CandidateStage)}
              value={stage ?? null}
              onChange={(next) => table.setFilter("stage", next)}
            />
            <SelectFilter
              label="Department"
              allLabel="All departments"
              options={(departments.data ?? []).map((dept) => ({
                value: dept.id,
                label: dept.name,
              }))}
              value={typeof departmentId === "string" ? departmentId : null}
              onChange={(next) => table.setFilter("departmentId", next)}
            />
          </div>
        }
      />
      {creating ? <CandidateForm close={() => setCreating(false)} /> : null}
    </Page>
  );
}
