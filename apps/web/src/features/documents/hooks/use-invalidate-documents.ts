import { type QueryKey, useQueryClient } from "@tanstack/react-query";
import {
  getListDocumentFoldersQueryKey,
  getListDocumentFolderOptionsQueryKey,
  getListDocumentTypesQueryKey,
  getListDocumentTypeOptionsQueryKey,
  getListEmployeeDocumentsQueryKey,
  getListMyDocumentsQueryKey,
  getListOrganizationDocumentsQueryKey,
  getGetEmployeeDocumentQueryKey,
} from "@/lib/api/generated/documents/documents";
import { getListMyNotificationsQueryKey } from "@/lib/api/generated/notifications/notifications";

export function documentKeys(id?: string): QueryKey[] {
  const keys: QueryKey[] = [
    getListEmployeeDocumentsQueryKey(),
    getListMyDocumentsQueryKey(),
    getListDocumentFoldersQueryKey(),
    getListDocumentFolderOptionsQueryKey(),
    getListDocumentTypesQueryKey(),
    getListDocumentTypeOptionsQueryKey(),
    getListOrganizationDocumentsQueryKey(),
    getListMyNotificationsQueryKey(),
  ];
  if (id) keys.push(getGetEmployeeDocumentQueryKey(id));
  return keys;
}
export function useInvalidateDocuments(id?: string) {
  const client = useQueryClient();
  return async () => {
    await Promise.all(documentKeys(id).map((queryKey) => client.invalidateQueries({ queryKey })));
  };
}
