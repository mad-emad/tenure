"use client";
import { TrashBinTrashIcon } from "@solar-icons/react/linear/trash-bin-trash";
import { ArrowUpIcon } from "@solar-icons/react/linear/arrow-up";
import { AddCircleIcon } from "@solar-icons/react/linear/add-circle";
import { FolderIcon } from "@solar-icons/react/linear/folder";
import { ErrorState } from "@/components/shared/error-state";
import { CardSkeleton } from "@/components/shared/skeletons";
import { useState } from "react";
import { useForm, useFieldArray, type Control } from "react-hook-form";
import type { z } from "zod";
import { zodResolver } from "@hookform/resolvers/zod";
import { Field } from "@/components/shared/field";
import { FormDialog } from "@/components/shared/form-dialog";
import { Page } from "@/components/shared/page";
import { PageHeader } from "@/components/shared/page-header";
import { RouteTabs } from "@/components/shared/route-tabs";
import { DataTable, type DataTableColumn } from "@/components/shared/data-table/data-table";
import { useTableState } from "@/components/shared/data-table/use-table-state";
import { Button } from "@/components/ui/button";
import {
  useListDocumentFolderOptions,
  useListDocumentTypeOptions,
  useListDocumentTypes,
  useCreateDocumentType,
  useUpdateDocumentType,
} from "@/lib/api/generated/documents/documents";
import type { ListDocumentTypesItem, DocumentTypeResponse } from "@/lib/api/generated/model";
import { applyProblemDetails } from "@/lib/api/problem";
import { typeSchema } from "../schemas";
import { useInvalidateDocuments } from "../hooks/use-invalidate-documents";
import { DeleteDocumentTypeDialog } from "./delete-document-dialogs";
import { DocumentFolders } from "./document-folders";

function CustomFields({ control }: { control: Control<z.infer<typeof typeSchema>> }) {
  const { fields, append, remove, move } = useFieldArray({ control, name: "fields" });
  return (
    <section className="grid gap-3">
      <h3 className="font-semibold">Custom fields</h3>
      {fields.map((field, i) => (
        <fieldset key={field.id} className="grid gap-3 rounded-lg border p-3">
          <legend>Field {i + 1}</legend>
          <Field variant="text" control={control} name={`fields.${i}.name`} label="Name" required />
          <Field
            variant="select"
            control={control}
            name={`fields.${i}.fieldType`}
            label="Format"
            options={[
              { value: "text", label: "Text" },
              { value: "number", label: "Number" },
              { value: "date", label: "Date" },
            ]}
          />
          <Field
            variant="checkbox"
            control={control}
            name={`fields.${i}.isMandatory`}
            label="Required"
          />
          <div>
            <Button type="button" variant="ghost" disabled={i === 0} onClick={() => move(i, i - 1)}>
              <ArrowUpIcon aria-hidden />
              Move up
            </Button>
            <Button type="button" variant="ghost" onClick={() => remove(i)}>
              <TrashBinTrashIcon aria-hidden />
              Remove
            </Button>
          </div>
        </fieldset>
      ))}
      <Button
        type="button"
        variant="outline"
        disabled={fields.length >= 20}
        onClick={() =>
          append({ name: "", fieldType: "text", isMandatory: false, documentTypeFieldId: null })
        }
      >
        <AddCircleIcon aria-hidden />
        Add field
      </Button>
    </section>
  );
}

function defaults(item: DocumentTypeResponse | null): z.infer<typeof typeSchema> {
  if (!item)
    return {
      name: "",
      description: "",
      documentFolderId: "",
      isMandatory: false,
      requiresFile: true,
      requiresVerification: true,
      hasExpiry: false,
      fields: [],
    };
  return {
    ...item,
    fields: item.fields.map((field) => ({ ...field, documentTypeFieldId: field.id })),
  };
}
function TypeForm({ item, close }: { item: DocumentTypeResponse | null; close: () => void }) {
  const form = useForm<z.infer<typeof typeSchema>>({
    resolver: zodResolver(typeSchema),
    defaultValues: defaults(item),
  });
  const folders = useListDocumentFolderOptions({ kind: "employee" });
  const refresh = useInvalidateDocuments();
  const create = useCreateDocumentType(),
    update = useUpdateDocumentType();
  return (
    <FormDialog
      open
      onOpenChange={(open) => {
        if (!open) close();
      }}
      form={form}
      title={item ? "Edit document type" : "Add document type"}
      submitLabel={item ? "Save changes" : "Add type"}
      onSubmit={async (data) => {
        try {
          if (item) await update.mutateAsync({ id: item.id, data });
          else await create.mutateAsync({ data });
          await refresh();
          close();
        } catch (error) {
          applyProblemDetails(form, error);
        }
      }}
    >
      <Field
        variant="select"
        control={form.control}
        name="documentFolderId"
        label="Folder"
        required
        options={(folders.data ?? []).map((folder) => ({ value: folder.id, label: folder.name }))}
      />
      <Field variant="text" control={form.control} name="name" label="Document type" required />
      <Field variant="textarea" control={form.control} name="description" label="Description" />
      <Field
        variant="checkbox"
        control={form.control}
        name="isMandatory"
        label="Required for every employee"
      />
      <Field variant="checkbox" control={form.control} name="requiresFile" label="Require a file" />
      <Field
        variant="checkbox"
        control={form.control}
        name="requiresVerification"
        label="Require verification"
      />
      <Field
        variant="checkbox"
        control={form.control}
        name="hasExpiry"
        label="Require an expiry date"
      />
      <CustomFields control={form.control} />
    </FormDialog>
  );
}
const columns: DataTableColumn<ListDocumentTypesItem>[] = [
  { id: "name", header: "Type", sortKey: "name", cell: (item) => item.name },
  { id: "folder", header: "Folder", sortKey: "folder", cell: (item) => item.folderName },
  { id: "mandatory", header: "Required", cell: (item) => (item.isMandatory ? "Yes" : "No") },
  { id: "fields", header: "Fields", cell: (item) => item.fieldCount },
  { id: "count", header: "Documents", cell: (item) => item.documentCount },
];
export function DocumentTypesPage() {
  const table = useTableState({ defaultSort: "name" });
  const types = useListDocumentTypes({ ...table.params });
  const options = useListDocumentTypeOptions();
  const [editing, setEditing] = useState<DocumentTypeResponse | null | undefined>();
  const [deleting, setDeleting] = useState<ListDocumentTypesItem | null>(null);
  return (
    <Page>
      <PageHeader
        title="Document types"
        tabs={<RouteTabs />}
        actions={
          <Button onClick={() => setEditing(null)}>
            <AddCircleIcon aria-hidden />
            Add type
          </Button>
        }
      />
      <DocumentFolders kind="employee" />
      {options.isError ? (
        <ErrorState variant="inline" error={options.error} onRetry={() => void options.refetch()} />
      ) : options.isPending ? (
        <CardSkeleton />
      ) : (
        <DataTable
          columns={columns}
          table={table}
          query={types}
          searchLabel="Search document types"
          emptyState={{
            icon: FolderIcon,
            title: "Add a folder and a document type to get started.",
          }}
          rowActions={(item) => [
            {
              label: "Edit type",
              onSelect: () => setEditing(options.data.find((type) => type.id === item.id)),
            },
            { label: "Delete type", onSelect: () => setDeleting(item) },
          ]}
        />
      )}
      {editing !== undefined ? (
        <TypeForm item={editing} close={() => setEditing(undefined)} />
      ) : null}
      {deleting ? (
        <DeleteDocumentTypeDialog record={deleting} onClose={() => setDeleting(null)} />
      ) : null}
    </Page>
  );
}
