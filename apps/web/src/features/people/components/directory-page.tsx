"use client";

import { UserIdIcon } from "@solar-icons/react/linear/user-id";
import { DataTable, type DataTableColumn } from "@/components/shared/data-table/data-table";
import { useTableState } from "@/components/shared/data-table/use-table-state";
import { Page } from "@/components/shared/page";
import { PageHeader } from "@/components/shared/page-header";
import { UserCell } from "@/components/shared/user-cell";
import type { EmployeeCard } from "@/lib/api/generated/model";
import { useListDirectory } from "@/lib/api/generated/people/people";
import { routes } from "@/lib/routes";
import { linkClasses } from "@/components/ui/focus";
import { CompanyDepartmentFilters } from "./people-filters";

const columns: DataTableColumn<EmployeeCard>[] = [
  {
    id: "name",
    header: "Name",
    sortKey: "name",
    // The row link opens the profile; a second link inside it would nest anchors (UI-41).
    cell: (p) => (
      <UserCell
        person={{
          displayName: p.name,
          pictureUrl: p.pictureUrl,
          secondary: p.jobTitle,
        }}
      />
    ),
  },
  {
    id: "department",
    header: "Department",
    cell: (p) => p.departmentName ?? "None",
  },
  {
    id: "email",
    header: "Work email",
    cell: (p) => (
      <a href={`mailto:${p.workEmail}`} className={linkClasses}>
        {p.workEmail}
      </a>
    ),
  },
];

// The directory: everyone whose employment has not ended, for anyone signed in (02-rules/people.md
// PPL-60). Only card fields are shown; the private profile is on the person's page.
export function DirectoryPage() {
  const table = useTableState({
    defaultSort: "name",
    filters: { companyId: {}, departmentId: {} },
  });
  const people = useListDirectory(table.params);

  return (
    <Page>
      <PageHeader title="Directory" description="Everyone in the organization." />
      <DataTable
        columns={columns}
        query={people}
        table={table}
        searchLabel="Search people"
        filters={<CompanyDepartmentFilters table={table} />}
        emptyState={{ icon: UserIdIcon, title: "No one is in the directory yet" }}
        rowHref={(p) => routes.person(p.id)}
      />
    </Page>
  );
}
