"use client";

import { DownloadIcon, PlusIcon } from "lucide-react";
import { useState } from "react";
import { Combobox } from "@/components/shared/combobox";
import { DataTable, type DataTableColumn } from "@/components/shared/data-table/data-table";
import { type TableState, useTableState } from "@/components/shared/data-table/use-table-state";
import { DateText, Money } from "@/components/shared/format";
import { Page } from "@/components/shared/page";
import { PageHeader } from "@/components/shared/page-header";
import { type PersonOption, PersonPicker } from "@/components/shared/person-picker";
import { StatusBadge } from "@/components/shared/status-badge";
import { Tabs, useTabParam } from "@/components/shared/url-tabs";
import { Button } from "@/components/ui/button";
import { Label } from "@/components/ui/label";
import { TabsContent } from "@/components/ui/tabs";
import {
  getExportLoansUrl,
  useListLoans,
  useListLoanTypes,
} from "@/lib/api/generated/compensation/compensation";
import {
  ExportLoansFormat,
  type ExportLoansStatus,
  type LoanListItem,
} from "@/lib/api/generated/model";
import { routes } from "@/lib/routes";
import { useEmployeeSearch } from "@/lib/api/use-employee-search";
import { loanStatusTabs, loanStatuses } from "../labels";
import { LoanTypesPanel } from "./loan-types-panel";

const pageTabs = [
  { value: "loans", label: "Loans" },
  { value: "types", label: "Loan types" },
];

const columns: DataTableColumn<LoanListItem>[] = [
  {
    id: "employee",
    header: "Employee",
    cell: (l) => (
      <span className="flex flex-col">
        <span className="font-medium">{l.employee.name}</span>
        <span className="text-xs text-muted-foreground">{l.employee.employeeNumber}</span>
        {l.employmentEndsOn === null ? null : (
          <span className="text-xs text-muted-foreground">
            Employment ends on <DateText value={l.employmentEndsOn} />
          </span>
        )}
      </span>
    ),
  },
  { id: "loanType", header: "Loan type", cell: (l) => l.loanTypeName },
  {
    id: "status",
    header: "Status",
    sortKey: "status",
    card: "badge",
    cell: (l) => <StatusBadge status={loanStatuses[l.status]} />,
  },
  {
    id: "amount",
    header: "Amount",
    sortKey: "amount",
    align: "end",
    card: "line",
    cell: (l) => <Money amount={l.amount} />,
  },
  {
    id: "submittedAt",
    header: "Submitted",
    sortKey: "submittedAt",
    card: "line",
    cell: (l) => <DateText value={l.submittedAt} />,
  },
  {
    id: "paidOutOn",
    header: "Paid out",
    hideable: true,
    card: "hidden",
    cell: (l) => (l.paidOutOn === null ? "—" : <DateText value={l.paidOutOn} />),
  },
  {
    id: "completedOn",
    header: "Completed",
    hideable: true,
    card: "hidden",
    cell: (l) => (l.completedOn === null ? "—" : <DateText value={l.completedOn} />),
  },
];

function LoansFilters({
  table,
  selectedPerson,
  onSelectPerson,
}: {
  table: TableState;
  selectedPerson: PersonOption | null;
  onSelectPerson: (person: PersonOption | null) => void;
}) {
  const typesQuery = useListLoanTypes({ pageSize: 100 });
  const employeeSearch = useEmployeeSearch();
  const loanTypeId =
    typeof table.filters["loanTypeId"] === "string" ? table.filters["loanTypeId"] : null;

  return (
    <>
      <div className="flex flex-col gap-1">
        <Label htmlFor="admin-loans-type" className="sr-only">
          Loan type
        </Label>
        <Combobox
          id="admin-loans-type"
          placeholder="All loan types"
          searchPlaceholder="Search loan types"
          emptyText="No loan type found."
          loading={typesQuery.isPending}
          options={(typesQuery.data?.items ?? []).map((t) => ({
            value: t.id,
            label: t.isActive ? t.name : `${t.name} (Switched off)`,
          }))}
          value={loanTypeId}
          onChange={(value) => table.setFilter("loanTypeId", value)}
        />
      </div>
      <div className="w-full sm:w-64">
        <Label htmlFor="admin-loans-employee" className="sr-only">
          Employee
        </Label>
        <PersonPicker
          id="admin-loans-employee"
          placeholder="All employees"
          people={employeeSearch.people}
          onSearch={employeeSearch.onSearch}
          loading={employeeSearch.loading}
          value={selectedPerson}
          onChange={(person) => {
            onSelectPerson(person);
            table.setFilter("employeeId", person?.id ?? null);
          }}
        />
      </div>
    </>
  );
}

function asExportStatus(value: unknown): ExportLoansStatus | undefined {
  if (
    value === "waiting" ||
    value === "approved" ||
    value === "paidOut" ||
    value === "completed" ||
    value === "rejected"
  ) {
    return value;
  }
  return undefined;
}

// Organization loan requests and loan types (LOAN-01 to LOAN-03, LOAN-20 to LOAN-23).
export function AdminLoansPage() {
  const [tab, setTab] = useTabParam("tab", "loans");
  const table = useTableState({
    defaultSort: "-submittedAt",
    filters: { status: {}, loanTypeId: {}, employeeId: {} },
  });
  const list = useListLoans(table.params, { query: { enabled: tab === "loans" } });
  const [selectedPerson, setSelectedPerson] = useState<PersonOption | null>(null);
  const [creatingType, setCreatingType] = useState(false);

  const status = table.filters["status"];
  const employeeFilter = table.filters["employeeId"];
  const activePerson =
    typeof employeeFilter === "string" && selectedPerson?.id === employeeFilter
      ? selectedPerson
      : null;

  const exportParams = {
    q: table.q === "" ? undefined : table.q,
    status: asExportStatus(status),
    loanTypeId:
      typeof table.filters["loanTypeId"] === "string" ? table.filters["loanTypeId"] : undefined,
    employeeId: typeof employeeFilter === "string" ? employeeFilter : undefined,
    sort: table.sort,
  };

  const actions =
    tab === "types" ? (
      <Button onClick={() => setCreatingType(true)}>
        <PlusIcon aria-hidden />
        Add loan type
      </Button>
    ) : (
      <>
        {[ExportLoansFormat.csv, ExportLoansFormat.xlsx].map((format) => (
          <Button key={format} variant="outline" asChild>
            <a href={getExportLoansUrl({ format, ...exportParams })} download>
              <DownloadIcon aria-hidden />
              {format === ExportLoansFormat.csv ? "Export CSV" : "Export Excel"}
            </a>
          </Button>
        ))}
      </>
    );

  return (
    <Page variant="wide">
      <PageHeader title="Loans" actions={actions} />
      <Tabs label="Loan sections" tabs={pageTabs} value={tab} onValueChange={setTab}>
        <TabsContent value="loans" className="flex flex-col gap-4">
          <Tabs
            label="Status"
            tabs={loanStatusTabs}
            value={typeof status === "string" ? status : "all"}
            onValueChange={(value) => table.setFilter("status", value === "all" ? null : value)}
          />
          <DataTable
            columns={columns}
            query={list}
            table={table}
            searchLabel="Search loans by employee name or number"
            filters={
              <LoansFilters
                table={table}
                selectedPerson={activePerson}
                onSelectPerson={setSelectedPerson}
              />
            }
            emptyState={{ title: "No loans yet." }}
            rowName={(l) => `${l.employee.name}, ${l.loanTypeName}`}
            rowHref={(l) => routes.loan(l.id)}
          />
        </TabsContent>
        <TabsContent value="types">
          <LoanTypesPanel
            creating={creatingType}
            onStartCreate={() => setCreatingType(true)}
            onCloseCreate={() => setCreatingType(false)}
          />
        </TabsContent>
      </Tabs>
    </Page>
  );
}
