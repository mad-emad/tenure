"use client";

import { WalletMoneyIcon } from "@solar-icons/react/linear/wallet-money";
import { useRouter } from "next/navigation";
import { parseAsString, useQueryState } from "nuqs";
import { Combobox } from "@/components/shared/combobox";
import { DataTable, type DataTableColumn } from "@/components/shared/data-table/data-table";
import { type TableState, useTableState } from "@/components/shared/data-table/use-table-state";
import { Money } from "@/components/shared/format";
import { Page } from "@/components/shared/page";
import { PageHeader } from "@/components/shared/page-header";
import { RouteTabs } from "@/components/shared/route-tabs";
import { Label } from "@/components/ui/label";
import { useListPayStructures } from "@/lib/api/generated/compensation/compensation";
import type { ListPayStructuresItem } from "@/lib/api/generated/model";
import {
  useListCompanyOptions,
  useListDepartmentOptions,
} from "@/lib/api/generated/organization/organization";
import { routes } from "@/lib/routes";
import { PayStructureSheet } from "./pay-structure-sheet";

const columns: DataTableColumn<ListPayStructuresItem>[] = [
  { id: "name", header: "Name", sortKey: "name", cell: (p) => p.name },
  {
    id: "employeeNumber",
    header: "Employee number",
    hideable: true,
    card: "hidden",
    cell: (p) => p.employeeNumber,
  },
  { id: "company", header: "Company", hideable: true, card: "hidden", cell: (p) => p.companyName },
  {
    id: "department",
    header: "Department",
    hideable: true,
    card: "hidden",
    cell: (p) => p.departmentName ?? "—",
  },
  {
    id: "basicSalary",
    header: "Basic salary",
    sortKey: "basicSalary",
    align: "end",
    card: "line",
    cell: (p) => <Money amount={p.basicSalary} />,
  },
  {
    id: "grossPay",
    header: "Gross pay",
    align: "end",
    hideable: true,
    card: "hidden",
    cell: (p) => <Money amount={p.grossPay} />,
  },
  {
    id: "netPay",
    header: "Net pay",
    sortKey: "netPay",
    align: "end",
    card: "line",
    cell: (p) => <Money amount={p.netPay} />,
  },
];

function OrgFilters({ table }: { table: TableState }) {
  const companies = useListCompanyOptions();
  const departments = useListDepartmentOptions();
  const companyId =
    typeof table.filters["companyId"] === "string" ? table.filters["companyId"] : null;
  const departmentId =
    typeof table.filters["departmentId"] === "string" ? table.filters["departmentId"] : null;

  return (
    <>
      <div className="flex flex-col gap-1">
        <Label htmlFor="compensation-company" className="sr-only">
          Company
        </Label>
        <Combobox
          id="compensation-company"
          placeholder="All companies"
          searchPlaceholder="Search companies"
          emptyText="No company found."
          loading={companies.isPending}
          options={(companies.data ?? []).map((c) => ({ value: c.id, label: c.name }))}
          value={companyId}
          onChange={(value) => table.setFilter("companyId", value)}
        />
      </div>
      <div className="flex flex-col gap-1">
        <Label htmlFor="compensation-department" className="sr-only">
          Department
        </Label>
        <Combobox
          id="compensation-department"
          placeholder="All departments"
          searchPlaceholder="Search departments"
          emptyText="No department found."
          loading={departments.isPending}
          options={(departments.data ?? []).map((d) => ({ value: d.id, label: d.name }))}
          value={departmentId}
          onChange={(value) => table.setFilter("departmentId", value)}
        />
      </div>
    </>
  );
}

// Every employee's pay structure (COMP-26): filtered by company and department, searched by name
// or employee number, sorted by name, basic salary or net pay.
export function PayStructuresPage() {
  const router = useRouter();
  const table = useTableState({
    defaultSort: "name",
    filters: { companyId: {}, departmentId: {} },
  });
  const list = useListPayStructures(table.params);
  const [person, setPerson] = useQueryState(
    "person",
    parseAsString.withOptions({ history: "push" }),
  );

  return (
    <Page>
      <PageHeader title="Compensation" tabs={<RouteTabs />} />
      <DataTable
        columns={columns}
        query={list}
        table={table}
        searchLabel="Search people by name or employee number"
        filters={<OrgFilters table={table} />}
        emptyState={{ icon: WalletMoneyIcon, title: "No pay structures yet." }}
        rowActions={(p) => [
          {
            label: p.can.edit ? "Manage pay & preview" : "View pay & preview",
            onSelect: () => void setPerson(p.id),
          },
          { label: "Open profile", onSelect: () => router.push(routes.person(p.id)) },
        ]}
      />
      {person !== null && (
        <PayStructureSheet employeeId={person} onClose={() => void setPerson(null)} />
      )}
    </Page>
  );
}
