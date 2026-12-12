import type { Metadata } from "next";
import { OrganizationDocumentsPage } from "@/features/documents/components/library";

export const metadata: Metadata = { title: "Organization documents" };

export default function Page() {
  return <OrganizationDocumentsPage />;
}
