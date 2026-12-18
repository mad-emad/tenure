"use client";

import { AddIcon } from "@solar-icons/react/linear/add";
import { BuildingsIcon } from "@solar-icons/react/linear/buildings";
import Link from "next/link";
import { useRouter } from "next/navigation";
import { useState } from "react";
import { ComboboxFilter } from "@/components/shared/data-table/select-filter";
import { DataTable, type DataTableColumn } from "@/components/shared/data-table/data-table";
import { useTableState } from "@/components/shared/data-table/use-table-state";
import { Page } from "@/components/shared/page";
import { ExportMenu } from "@/components/shared/export-menu";
import { PageHeader, primaryActionClasses } from "@/components/shared/page-header";
import { Button } from "@/components/ui/button";
import type { ListCompaniesItem } from "@/lib/api/generated/model";
import { ExportCompaniesFormat } from "@/lib/api/generated/model/exportCompaniesFormat";
import {
  getExportCompaniesUrl,
  useListCompanies,
  useListCompanyOptions,
} from "@/lib/api/generated/organization/organization";
import { routes } from "@/lib/routes";
import { DeleteCompanyDialog } from "./delete-company-dialog";
import { PeopleCount } from "./people-count";

const columns: DataTableColumn<ListCompaniesItem>[] = [
  {
    // The name people use, with the name on its papers under it when the two differ.
    id: "name",
    header: "Name",
    sortKey: "name",
    cell: (c) => c.name,
    note: (c) => (c.legalName === c.name ? null : c.legalName),
  },
  {
    id: "people",
    header: "People",
    card: "badge",
    align: "end",
    cell: (c) => <PeopleCount count={c.peopleCount} />,
  },
  {
    id: "parent",
    header: "Parent company",
    cell: (c) => c.parentCompany?.name ?? <span className="text-muted-foreground">None</span>,
  },
  {
    id: "registrationNumber",
    header: "Identification number",
    cell: (c) => <span className="tabular-nums">{c.registrationNumber}</span>,
  },
];

// The companies of the organization (02-rules/organization.md ORG-10 to ORG-16): searched,
// sorted and filtered by parent on the server, exported with the same filters (X-51). The page
// is in the Organization area, so every person who opens it is an Admin (API-25).
export function CompaniesPage() {
  const router = useRouter();
  const table = useTableState({ defaultSort: "name", filters: { parentCompanyId: {} } });
  const companies = useListCompanies(table.params);
  const options = useListCompanyOptions();
  const [deleting, setDeleting] = useState<ListCompaniesItem | null>(null);
  const parent = table.filters.parentCompanyId;
  const parentId = typeof parent === "string" ? parent : null;
  const exportParams = {
    q: table.q === "" ? undefined : table.q,
    parentCompanyId: parentId ?? undefined,
    sort: table.sort,
  };

  const addButton = (
    <Button asChild className={primaryActionClasses}>
      <Link href={routes.admin.companyNew}>
        <AddIcon aria-hidden />
        Add company
      </Link>
    </Button>
  );

  return (
    <Page>
      <PageHeader
        title="Companies"
        actions={
          <>
            <ExportMenu
              csvHref={getExportCompaniesUrl({
                format: ExportCompaniesFormat.csv,
                ...exportParams,
              })}
              excelHref={getExportCompaniesUrl({
                format: ExportCompaniesFormat.xlsx,
                ...exportParams,
              })}
            />
            {addButton}
          </>
        }
      />
      <DataTable
        columns={columns}
        query={companies}
        table={table}
        searchLabel="Search companies"
        filters={
          <ComboboxFilter
            label="Parent company"
            allLabel="Any parent company"
            searchPlaceholder="Search companies"
            options={(options.data ?? []).map((c) => ({ value: c.id, label: c.name }))}
            loading={options.isPending}
            value={parentId}
            onChange={(value) => table.setFilter("parentCompanyId", value)}
          />
        }
        emptyState={{ icon: BuildingsIcon, title: "No companies yet", action: addButton }}
        rowHref={(c) => routes.admin.company(c.id)}
        rowActions={(c) => [
          { label: "Edit", onSelect: () => router.push(routes.admin.companyEdit(c.id)) },
          { label: "Delete", onSelect: () => setDeleting(c), destructive: true },
        ]}
      />
      {deleting !== null && (
        <DeleteCompanyDialog
          company={deleting}
          onClose={() => setDeleting(null)}
          onDeleted={() => setDeleting(null)}
        />
      )}
    </Page>
  );
}
