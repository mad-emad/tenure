import { z } from "zod";
import type {
  CreateDocumentFolderRequest,
  DocumentTypeRequest,
  UpdateOrganizationDocumentRequest,
  RejectEmployeeDocumentRequest,
  DocumentTypeResponse,
} from "@/lib/api/generated/model";
import { DocumentFolderKind, CustomFieldType } from "@/lib/api/generated/model";
const name = z.string().trim().min(1, "Enter a name.");
const folder = z.string().min(1, "Choose a folder.");
const description = z.string().trim().max(500);
export const folderSchema = z.object({
  name: name.max(100),
  description,
  kind: z.enum(DocumentFolderKind),
}) satisfies z.ZodType<CreateDocumentFolderRequest>;
export const typeSchema = z.object({
  name: name.max(100),
  description,
  documentFolderId: folder,
  isMandatory: z.boolean(),
  requiresFile: z.boolean(),
  requiresVerification: z.boolean(),
  hasExpiry: z.boolean(),
  fields: z
    .array(
      z.object({
        documentTypeFieldId: z.string().nullable(),
        name: name.max(100),
        fieldType: z.enum(CustomFieldType),
        isMandatory: z.boolean(),
      }),
    )
    .max(20),
}) satisfies z.ZodType<DocumentTypeRequest>;
export const librarySchema = z.object({
  name: name.max(200),
  description: z.string().trim().max(1000),
  documentFolderId: folder,
  expiresOn: z.iso.date().nullable(),
}) satisfies z.ZodType<UpdateOrganizationDocumentRequest>;
export const rejectSchema = z.object({
  reason: z.string().trim().min(1, "Explain what needs to change.").max(500),
}) satisfies z.ZodType<RejectEmployeeDocumentRequest>;
// The upload form. `fieldValues` matches the API's member, so its errors
// (`fieldValues[1].value`) land on their inputs (WEB-26). A Date field is a `DateField`, which
// emits `null` when cleared (UI-46); an empty value is sent as "".
export function uploadSchema(type: DocumentTypeResponse) {
  return z
    .object({
      expiresOn: z.iso.date().nullable(),
      fieldValues: z.array(
        z.object({
          documentTypeFieldId: z.string(),
          value: z
            .string()
            .trim()
            .max(500)
            .nullable()
            .transform((value) => value ?? ""),
        }),
      ),
    })
    .superRefine((input, ctx) => {
      if (type.hasExpiry && !input.expiresOn)
        ctx.addIssue({ code: "custom", message: "Choose an expiry date.", path: ["expiresOn"] });
      input.fieldValues.forEach(({ value }, index) => {
        const field = type.fields[index];
        if (field?.isMandatory && !value)
          ctx.addIssue({
            code: "custom",
            message: "Enter " + field.name + ".",
            path: ["fieldValues", index, "value"],
          });
      });
    });
}
export type UploadFormInput = z.input<ReturnType<typeof uploadSchema>>;
export type UploadFormOutput = z.output<ReturnType<typeof uploadSchema>>;
export const documentSamples = [
  { key: "sample/passport.png", label: "Passport" },
  { key: "sample/id-card.png", label: "ID card" },
  { key: "sample/contract.pdf", label: "Contract" },
  { key: "sample/certificate.pdf", label: "Certificate" },
];
export const librarySamples = [
  { key: "sample/handbook.pdf", label: "Handbook" },
  { key: "sample/policy.pdf", label: "Policy" },
];
