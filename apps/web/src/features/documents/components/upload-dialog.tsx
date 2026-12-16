"use client";
import { zodResolver } from "@hookform/resolvers/zod";
import { useForm } from "react-hook-form";
import { DateField } from "@/components/shared/date-fields";
import { Field } from "@/components/shared/field";
import { FormDialog } from "@/components/shared/form-dialog";
import { notify } from "@/components/shared/notify";
import { StatusBadge } from "@/components/shared/status-badge";
import { useUploadEmployeeDocument } from "@/lib/api/generated/documents/documents";
import type { DocumentTypeResponse, DocumentsRulesExpiryState } from "@/lib/api/generated/model";
import { applyProblemDetails, refreshOnStateChanged } from "@/lib/api/problem";
import { useInvalidateDocuments } from "../hooks/use-invalidate-documents";
import {
  documentSamples,
  type UploadFormInput,
  type UploadFormOutput,
  uploadSchema,
} from "../schemas";
import { FileChoice, useFileChoice } from "./file-choice";

export type Owner = { employeeId?: string | undefined };
export function UploadDialog({
  type,
  employeeId,
  close,
}: Owner & { type: DocumentTypeResponse; close: () => void }) {
  const form = useForm<UploadFormInput, unknown, UploadFormOutput>({
    resolver: zodResolver(uploadSchema(type)),
    defaultValues: {
      expiresOn: null,
      fieldValues: type.fields.map((field) => ({
        documentTypeFieldId: field.id,
        value: field.fieldType === "date" ? null : "",
      })),
    },
  });
  const choice = useFileChoice();
  const mutation = useUploadEmployeeDocument();
  const refresh = useInvalidateDocuments();
  return (
    <FormDialog
      open
      onOpenChange={(open) => {
        if (!open) close();
      }}
      form={form}
      title={"Upload " + type.name}
      description={type.description}
      submitLabel="Upload document"
      onSubmit={async (values) => {
        if (!choice.valid(type.requiresFile)) return;
        try {
          await mutation.mutateAsync({
            data: {
              documentTypeId: type.id,
              ...(employeeId ? { employeeId } : {}),
              ...(values.expiresOn ? { expiresOn: values.expiresOn } : {}),
              fieldValues: JSON.stringify(values.fieldValues),
              ...choice.data,
            },
          });
          await refresh();
          notify.success("Document uploaded.");
          close();
        } catch (error) {
          refreshOnStateChanged(error, refresh);
          applyProblemDetails(form, error);
        }
      }}
    >
      {type.hasExpiry ? (
        <DateField label="Expiry date" name="expiresOn" control={form.control} required />
      ) : null}
      {type.fields.map((field, index) =>
        field.fieldType === "date" ? (
          <DateField
            key={field.id}
            name={`fieldValues.${index}.value`}
            control={form.control}
            label={field.name}
            required={field.isMandatory}
          />
        ) : (
          <Field
            key={field.id}
            variant="text"
            name={`fieldValues.${index}.value`}
            control={form.control}
            label={field.name}
            required={field.isMandatory}
            hint={
              field.fieldType === "number" ? "Use a period as the decimal separator." : undefined
            }
          />
        ),
      )}
      <FileChoice choice={choice} required={type.requiresFile} samples={documentSamples} />
    </FormDialog>
  );
}
export function Expiry({ state }: { state: DocumentsRulesExpiryState }) {
  if (state === "expired") return <StatusBadge status="expired" />;
  if (state === "expiring") return <StatusBadge status="expiringSoon" />;
  return null;
}
