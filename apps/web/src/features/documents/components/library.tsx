"use client";
import { useState } from "react";
import { useForm } from "react-hook-form";
import { zodResolver } from "@hookform/resolvers/zod";
import { useTableState } from "@/components/shared/data-table/use-table-state";
import { DataTable, type DataTableColumn } from "@/components/shared/data-table/data-table";
import { SelectFilter } from "@/components/shared/data-table/select-filter";
import { Field } from "@/components/shared/field";
import { DateField } from "@/components/shared/date-fields";
import { DateText } from "@/components/shared/format";
import { FormDialog } from "@/components/shared/form-dialog";
import { ConfirmDialog } from "@/components/shared/confirm-dialog";
import { RecordAttachments } from "@/components/shared/record-attachments";
import { Page } from "@/components/shared/page";
import { PageHeader } from "@/components/shared/page-header";
import { RouteTabs } from "@/components/shared/route-tabs";
import { Tabs, useTabParam } from "@/components/shared/url-tabs";
import { Button } from "@/components/ui/button";
import {
  useListOrganizationDocuments,
  useListDocumentFolderOptions,
  useCreateOrganizationDocument,
  useUpdateOrganizationDocument,
  useDeleteOrganizationDocument,
  useAddOrganizationDocumentFile,
  useDeleteOrganizationDocumentFile,
} from "@/lib/api/generated/documents/documents";
import type { ListOrganizationDocumentsItem as Item } from "@/lib/api/generated/model";
import { applyProblemDetails } from "@/lib/api/problem";
import { useInvalidateDocuments } from "../hooks/use-invalidate-documents";
import { librarySchema, librarySamples } from "../schemas";
import { DocumentFolders } from "./document-folders";
import { DocumentsProfileTab, Expiry } from "./documents-profile-tab";
import { FileChoice, useFileChoice } from "./file-choice";

function LibraryForm({ item, close }: { item: Item | null; close: () => void }) {
  const form = useForm({
    resolver: zodResolver(librarySchema),
    defaultValues: defaults(item),
  });
  const folders = useListDocumentFolderOptions({ kind: "organization" });
  const choice = useFileChoice();
  const create = useCreateOrganizationDocument(),
    update = useUpdateOrganizationDocument();
  const refresh = useInvalidateDocuments();
  return (
    <FormDialog
      form={form}
      title={item ? "Edit document" : "Add document"}
      submitLabel={item ? "Save changes" : "Add document"}
      open
      onOpenChange={(open) => {
        if (!open) close();
      }}
      onSubmit={async (data) => {
        try {
          if (item) await update.mutateAsync({ id: item.id, data });
          else {
            if (!choice.valid(true)) return;
            const { expiresOn, ...rest } = data;
            await create.mutateAsync({
              data: { ...rest, ...(expiresOn ? { expiresOn } : {}), ...choice.data },
            });
          }
          await refresh();
          close();
        } catch (error) {
          applyProblemDetails(form, error);
        }
      }}
    >
      <Field variant="text" name="name" label="Name" required control={form.control} />
      <Field
        variant="select"
        name="documentFolderId"
        label="Folder"
        required
        control={form.control}
        options={(folders.data ?? []).map((folder) => ({ value: folder.id, label: folder.name }))}
      />
      <Field variant="textarea" name="description" label="Description" control={form.control} />
      <DateField name="expiresOn" label="Expiry date" control={form.control} />
      {item ? null : <FileChoice choice={choice} samples={librarySamples} required />}
    </FormDialog>
  );
}

function LibraryItem({ item, admin }: { item: Item; admin: boolean }) {
  const add = useAddOrganizationDocumentFile(),
    remove = useDeleteOrganizationDocumentFile();
  const refresh = useInvalidateDocuments();
  const { id } = item;
  return (
    <div className="grid gap-2 wrap-anywhere whitespace-normal">
      <strong>{item.name}</strong>
      {item.description ? <p>{item.description}</p> : null}
      <RecordAttachments
        files={item.files.map((file) => ({ ...file, fileName: file.name }))}
        editable={admin && item.canManage}
        limit={10}
        minimum={1}
        pending={add.isPending}
        samples={librarySamples}
        upload={async (data) => {
          await add.mutateAsync({ id, data });
          await refresh();
        }}
        detach={async (fileId) => {
          await remove.mutateAsync({ id, fileId });
          await refresh();
        }}
      />
    </div>
  );
}
function Library({ admin = false }: { admin?: boolean }) {
  const table = useTableState({ defaultSort: "name", filters: { documentFolderId: {} } });
  const folders = useListDocumentFolderOptions({ kind: "organization" });
  const selected = table.filters["documentFolderId"];
  const query = useListOrganizationDocuments({ ...table.params });
  const [editing, setEditing] = useState<Item | null | undefined>();
  const [deleting, setDeleting] = useState<Item | null>(null);
  const remove = useDeleteOrganizationDocument();
  const refresh = useInvalidateDocuments();
  return (
    <>
      {admin ? (
        <div className="flex justify-end">
          <Button onClick={() => setEditing(null)}>Add document</Button>
        </div>
      ) : null}
      <DataTable
        table={table}
        query={query}
        columns={columnsFor(admin)}
        searchLabel="Search organization documents"
        emptyState={{ title: "No documents have been shared yet." }}
        filters={
          <SelectFilter
            label="Folder"
            allLabel="All folders"
            options={(folders.data ?? []).map((folder) => ({
              value: folder.id,
              label: folder.name,
            }))}
            value={typeof selected === "string" ? selected : null}
            onChange={(next) => table.setFilter("documentFolderId", next)}
          />
        }
        {...(admin
          ? {
              rowActions: (item: Item) =>
                item.canManage
                  ? [
                      { label: "Edit", onSelect: () => setEditing(item) },
                      { label: "Delete", onSelect: () => setDeleting(item) },
                    ]
                  : [],
            }
          : {})}
      />
      {editing !== undefined ? (
        <LibraryForm item={editing} close={() => setEditing(undefined)} />
      ) : null}
      {deleting ? (
        <ConfirmDialog
          open
          onOpenChange={(open) => {
            if (!open) setDeleting(null);
          }}
          title={"Delete " + deleting.name + "?"}
          description="All files will be permanently removed."
          confirmLabel="Delete document"
          destructive
          onConfirm={async () => {
            await remove.mutateAsync({ id: deleting.id });
            await refresh();
          }}
        />
      ) : null}
    </>
  );
}
export function OrganizationDocumentsPage() {
  return (
    <Page>
      <PageHeader title="Organization documents" tabs={<RouteTabs />} />
      <DocumentFolders kind="organization" />
      <Library admin />
    </Page>
  );
}
export function MyDocumentsPage() {
  const [tab, setTab] = useTabParam("tab", "mine");
  return (
    <Page>
      <PageHeader title="Documents" />
      <Tabs
        label="Documents"
        tabs={[
          { value: "mine", label: "My documents" },
          { value: "organization", label: "Organization" },
        ]}
        value={tab}
        onValueChange={setTab}
      />
      {tab === "organization" ? <Library /> : <DocumentsProfileTab />}
    </Page>
  );
}

function columnsFor(admin: boolean): DataTableColumn<Item>[] {
  return [
    {
      id: "name",
      header: "Document",
      sortKey: "name",
      cell: (item) => <LibraryItem item={item} admin={admin} />,
    },
    { id: "folder", header: "Folder", cell: (item) => item.folderName },
    {
      id: "expiresOn",
      header: "Expiry",
      sortKey: "expiresOn",
      cell: (item) => (item.expiresOn ? <DateText value={item.expiresOn} /> : "—"),
    },
    {
      id: "expiry",
      header: "Status",
      card: "badge",
      cell: (item) => <Expiry state={item.expiry} />,
    },
    {
      id: "updatedAt",
      header: "Updated",
      sortKey: "updatedAt",
      cell: (item) => <DateText value={item.updatedAt} />,
    },
  ];
}
function defaults(item: Item | null) {
  return {
    documentFolderId: item?.documentFolderId ?? "",
    name: item?.name ?? "",
    description: item?.description ?? "",
    expiresOn: item?.expiresOn ?? null,
  };
}
