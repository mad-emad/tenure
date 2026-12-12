import { expect, it } from "vitest";
import { uploadSchema, folderSchema, typeSchema, librarySchema, rejectSchema } from "./schemas";
it("requires mandatory field values and expiry dates", () => {
  const schema = uploadSchema({
    id: "a",
    documentFolderId: "folder",
    name: "ID",
    description: "",
    folderName: "Identity",
    isMandatory: true,
    requiresFile: true,
    requiresVerification: true,
    hasExpiry: true,
    documentCount: 0,
    fields: [{ id: "f", name: "Number", position: 0, fieldType: "text", isMandatory: true }],
  });
  const values = [{ documentTypeFieldId: "f", value: " 42 " }];
  expect(schema.safeParse({ expiresOn: null, values }).success).toBe(false);
  expect(schema.parse({ expiresOn: "2030-01-01", values }).values[0]?.value).toBe("42");
  expect(
    schema.safeParse({
      expiresOn: "2030-01-01",
      values: [{ documentTypeFieldId: "f", value: " " }],
    }).success,
  ).toBe(false);
});
it("rejects blank names, missing folders and empty rejections", () => {
  expect(folderSchema.safeParse({ name: " ", kind: "employee", description: "" }).success).toBe(
    false,
  );
  expect(
    librarySchema.safeParse({ documentFolderId: "", name: "A", description: "", expiresOn: null })
      .success,
  ).toBe(false);
  expect(rejectSchema.safeParse({ reason: "  " }).success).toBe(false);
  expect(
    typeSchema.safeParse({
      documentFolderId: "",
      name: "Contract",
      description: "",
      requiresFile: false,
      requiresVerification: false,
      isMandatory: true,
      hasExpiry: false,
      fields: [],
    }).success,
  ).toBe(false);
});
