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
    fields: [{ id: "f", name: "Number", position: 0, fieldType: "text", isMandatory: true }],
  });
  const fieldValues = [{ documentTypeFieldId: "f", value: " 42 " }];
  expect(schema.safeParse({ expiresOn: null, fieldValues }).success).toBe(false);
  expect(schema.parse({ expiresOn: "2030-01-01", fieldValues }).fieldValues[0]?.value).toBe("42");
  for (const value of [" ", null]) {
    const result = schema.safeParse({
      expiresOn: "2030-01-01",
      fieldValues: [{ documentTypeFieldId: "f", value }],
    });
    expect(result.error?.issues.map((issue) => issue.path)).toEqual([["fieldValues", 0, "value"]]);
  }
});
it("accepts a cleared optional date field as an empty value (UI-46)", () => {
  const schema = uploadSchema({
    id: "a",
    documentFolderId: "folder",
    name: "Visa",
    description: "",
    folderName: "Identity",
    isMandatory: false,
    requiresFile: false,
    requiresVerification: false,
    hasExpiry: false,
    fields: [{ id: "d", name: "Issued on", position: 0, fieldType: "date", isMandatory: false }],
  });
  const parsed = schema.parse({
    expiresOn: null,
    fieldValues: [{ documentTypeFieldId: "d", value: null }],
  });
  expect(parsed.fieldValues).toEqual([{ documentTypeFieldId: "d", value: "" }]);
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
