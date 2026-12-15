"use client";
import { DocumentTextIcon } from "@solar-icons/react/linear/document-text";
import { useState } from "react";
import { Page } from "@/components/shared/page";
import { PageHeader } from "@/components/shared/page-header";
import { RouteTabs } from "@/components/shared/route-tabs";
import { Tabs, useTabParam } from "@/components/shared/url-tabs";
import { DataTable, type DataTableColumn } from "@/components/shared/data-table/data-table";
import { useTableState, type TableState } from "@/components/shared/data-table/use-table-state";
import { SelectFilter } from "@/components/shared/data-table/select-filter";
import { DateText } from "@/components/shared/format";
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
import { UploadDialog } from "./documents-profile-tab";

const labels = {
  waiting: "Waiting verification",
  verified: "Verified",
  rejected: "Rejected",
  expiring: "Expiring within 30 days",
  expired: "Expired",
  required: "Required outstanding",
};
const columns: DataTableColumn<Item>[] = [
  {
    id: "employeeName",
    header: "Employee",
    sortKey: "employeeName",
    cell: (item) => item.employeeName + " · " + item.employeeNumber,
  },
  { id: "typeName", header: "Type", sortKey: "typeName", cell: (item) => item.typeName },
  {
    id: "expiresOn",
    header: "Expiry",
    sortKey: "expiresOn",
    cell: (item) => (item.expiresOn ? <DateText value={item.expiresOn} /> : "—"),
  },
  {
    id: "createdAt",
    header: "Uploaded",
    sortKey: "createdAt",
    cell: (item) => (item.createdAt ? <DateText value={item.createdAt} /> : "—"),
  },
];
function Filters({ table }: { table: TableState }) {
  const folders = useListDocumentFolderOptions({ kind: "employee" });
  const types = useListDocumentTypeOptions();
  const companies = useListCompanyOptions();
  const departments = useListDepartmentOptions();
  const filters = [
    { key: "documentFolderId", label: "Folder", data: folders.data },
    { key: "documentTypeId", label: "Type", data: types.data },
    { key: "companyId", label: "Company", data: companies.data },
    { key: "departmentId", label: "Department", data: departments.data },
  ];
  return (
    <div className="grid gap-3 sm:grid-cols-2">
      {filters.map(({ key, label, data }) => {
        const selected = table.filters[key];
        return (
          <SelectFilter
            key={key}
            label={label}
            allLabel="All"
            value={typeof selected === "string" ? selected : null}
            onChange={(next) => table.setFilter(key, next)}
            options={(data ?? []).map((item) => ({ value: item.id, label: item.name }))}
          />
        );
      })}
    </div>
  );
}
export function EmployeeDocumentsPage() {
  const [selected, setSelected] = useTabParam("tab", "waiting");
  const tab = Object.values(ListEmployeeDocumentsTab).find((key) => key === selected) ?? "waiting";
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
      <Tabs
        label="Document status"
        value={tab}
        onValueChange={setSelected}
        tabs={Object.values(ListEmployeeDocumentsTab).map((value) => ({
          value,
          label: labels[value],
        }))}
      />
      <DataTable
        table={table}
        query={query}
        columns={columns}
        rowName={(item) => item.employeeName}
        getRowId={(item) => item.documentId ?? item.employeeId + "-" + item.documentTypeId}
        searchLabel="Search by employee name or number"
        filters={<Filters table={table} />}
        emptyState={{ icon: DocumentTextIcon, title: "No documents in this tab." }}
        {...(tab === "required"
          ? {
              rowActions: (item: Item) => [
                { label: "Upload document", onSelect: () => setUpload(item) },
              ],
            }
          : { rowHref: (item: Item) => routes.document(item.id) })}
      />
      {upload && type ? (
        <UploadDialog type={type} employeeId={upload.employeeId} close={() => setUpload(null)} />
      ) : null}
    </Page>
  );
}
