import { it, expect } from "vitest";
import {
  getListMyDocumentsQueryKey,
  getGetEmployeeDocumentQueryKey,
  getListEmployeeDocumentsQueryKey,
} from "@/lib/api/generated/documents/documents";
import { documentKeys } from "./use-invalidate-documents";
it("refreshes employee history, admin queues and the selected document", () => {
  const keys = documentKeys("selected");
  expect(keys).toContainEqual(getListMyDocumentsQueryKey());
  expect(keys).toContainEqual(getListEmployeeDocumentsQueryKey());
  expect(keys).toContainEqual(getGetEmployeeDocumentQueryKey("selected"));
  expect(keys).not.toContainEqual(getGetEmployeeDocumentQueryKey("another"));
});
