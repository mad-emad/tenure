"use client";
import { DocumentTextIcon } from "@solar-icons/react/linear/document-text";
import { useMemo, useState } from "react";
import { Page } from "@/components/shared/page";
import { PageHeader } from "@/components/shared/page-header";
import { RouteTabs } from "@/components/shared/route-tabs";
import { useTabParam } from "@/components/shared/url-tabs";
import { DataTable, type DataTableColumn } from "@/components/shared/data-table/data-table";
import { useTableState, type TableState } from "@/components/shared/data-table/use-table-state";
import { SelectFilter } from "@/components/shared/data-table/select-filter";
import { DateText } from "@/components/shared/format";
import { focusRing } from "@/components/ui/focus";
import { cn } from "@/lib/utils";
import {
  useListCompanyOptions,
  useListDepartmentOptions,
} from "@/lib/api/generated/organization/organization";
import {
  useListDocumentFolderOptions,
  useListDocumentTypeOptions,
  useListEmployeeDocuments,
} from "@/lib/api/generated/documents/documents";
import {
  ListEmployeeDocumentsTab,
  type ListEmployeeDocumentsItem as Item,
} from "@/lib/api/generated/model";
import { routes } from "@/lib/routes";
import { UploadDialog } from "./upload-dialog";

type Tab = ListEmployeeDocumentsTab;
const tabs = Object.values(ListEmployeeDocumentsTab);

// Short names, so the six states sit side by side and wrap on a phone instead of scrolling.
const labels: Record<Tab, string> = {
  waiting: "Waiting",
  verified: "Verified",
  rejected: "Rejected",
  expiring: "Expiring soon",
  expired: "Expired",
  required: "Missing",
};

// What each state means, said once under the chips.
const hints: Record<Tab, string> = {
  waiting: "Uploaded and waiting for verification.",
  verified: "Checked and accepted.",
  rejected: "Sent back to the employee.",
  expiring: "Verified documents that expire within 30 days.",
  expired: "Documents past their expiry date.",
  required: "Required documents nobody has uploaded yet.",
};

const expiryTone: Partial<Record<Tab, string>> = {
  expiring: "text-warning-foreground",
  expired: "text-danger-foreground",
};

function columnsFor(tab: Tab): DataTableColumn<Item>[] {
  const employee: DataTableColumn<Item> = {
    id: "employeeName",
    header: "Employee",
    sortKey: "employeeName",
    cell: (item) => (
      <span className="flex min-w-0 flex-col">
        <span className="font-medium">{item.employeeName}</span>
        <span className="text-xs font-normal text-muted-foreground tabular-nums">
          {item.employeeNumber}
        </span>
      </span>
    ),
  };
  const type: DataTableColumn<Item> = {
    id: "typeName",
    header: "Document",
    sortKey: "typeName",
    cell: (item) => item.typeName,
  };
  if (tab === "required") {
    return [employee, type];
  }
  return [
    employee,
    type,
    {
      id: "expiresOn",
      header: "Expires",
      sortKey: "expiresOn",
      cell: (item) =>
        item.expiresOn ? (
          <span className={expiryTone[tab]}>
            <DateText value={item.expiresOn} />
          </span>
        ) : (
          <span className="text-muted-foreground">No expiry</span>
        ),
    },
    {
      id: "createdAt",
      header: "Uploaded",
      sortKey: "createdAt",
      card: "hidden",
      cell: (item) => (item.createdAt ? <DateText value={item.createdAt} /> : null),
    },
  ];
}

// One state of the documents as a chip with how many are in it under the current filters.
function StateChip({
  tab,
  pressed,
  params,
  onPress,
}: {
  tab: Tab;
  pressed: boolean;
  params: TableState["params"];
  onPress: () => void;
}) {
  // A count needs the filters only; the open tab's sort may not exist on this one.
  const count = useListEmployeeDocuments({ ...params, sort: undefined, tab, page: 1, pageSize: 1 });
  return (
    <button
      type="button"
      aria-pressed={pressed}
      onClick={onPress}
      className={cn(
        focusRing,
        "inline-flex h-9 items-center gap-2 rounded-full border px-3.5 text-sm font-medium transition-colors duration-150 ease-out",
        pressed
          ? "border-foreground bg-foreground text-background"
          : "text-muted-foreground hover:bg-accent hover:text-foreground",
      )}
    >
      {labels[tab]}
      {count.data === undefined ? null : (
        <span className={cn("tabular-nums", pressed ? "opacity-70" : "text-foreground")}>
          {count.data.total}
        </span>
      )}
    </button>
  );
}

function Filters({ table }: { table: TableState }) {
  const folders = useListDocumentFolderOptions({ kind: "employee" });
  const types = useListDocumentTypeOptions();
  const companies = useListCompanyOptions();
  const departments = useListDepartmentOptions();
  const filters = [
    { key: "documentFolderId", label: "Folder", all: "All folders", data: folders.data },
    { key: "documentTypeId", label: "Type", all: "All types", data: types.data },
    { key: "companyId", label: "Company", all: "All companies", data: companies.data },
    { key: "departmentId", label: "Department", all: "All departments", data: departments.data },
  ];
  return (
    <>
      {filters.map(({ key, label, all, data }) => {
        const selected = table.filters[key];
        return (
          <SelectFilter
            key={key}
            label={label}
            allLabel={all}
            value={typeof selected === "string" ? selected : null}
            onChange={(next) => table.setFilter(key, next)}
            options={(data ?? []).map((item) => ({ value: item.id, label: item.name }))}
          />
        );
      })}
    </>
  );
}

export function EmployeeDocumentsPage() {
  const [selected, setSelected] = useTabParam("tab", "waiting");
  const tab = tabs.find((key) => key === selected) ?? "waiting";
  const columns = useMemo(() => columnsFor(tab), [tab]);
  const table = useTableState({
    defaultSort:
      tab === "required"
        ? "employeeName"
        : tab === "expired" || tab === "expiring"
          ? "expiresOn"
          : "-createdAt",
    filters: { documentFolderId: {}, documentTypeId: {}, companyId: {}, departmentId: {} },
  });
  const query = useListEmployeeDocuments({ ...table.params, tab });
  const [upload, setUpload] = useState<Item | null>(null);
  const types = useListDocumentTypeOptions();
  const type = types.data?.find((item) => item.id === upload?.documentTypeId);
  return (
    <Page>
      <PageHeader title="Employee documents" tabs={<RouteTabs />} />
      <section aria-label="Document state" className="flex flex-col gap-2">
        <div className="flex flex-wrap gap-2">
          {tabs.map((value) => (
            <StateChip
              key={value}
              tab={value}
              pressed={value === tab}
              params={table.params}
              onPress={() => setSelected(value)}
            />
          ))}
        </div>
        <p className="text-sm text-muted-foreground">{hints[tab]}</p>
      </section>
      <DataTable
        table={table}
        query={query}
        columns={columns}
        rowName={(item) => item.employeeName}
        getRowId={(item) => item.documentId ?? item.employeeId + "-" + item.documentTypeId}
        searchLabel="Search by employee name or number"
        filters={<Filters table={table} />}
        emptyState={{ icon: DocumentTextIcon, title: `No ${labels[tab].toLowerCase()} documents.` }}
        {...(tab === "required"
          ? {
              // The one thing to do with a missing document; a lone action is its own button.
              rowActions: (item: Item) => [{ label: "Upload", onSelect: () => setUpload(item) }],
            }
          : { rowHref: (item: Item) => routes.document(item.id) })}
      />
      {upload && type ? (
        <UploadDialog type={type} employeeId={upload.employeeId} close={() => setUpload(null)} />
      ) : null}
    </Page>
  );
}
