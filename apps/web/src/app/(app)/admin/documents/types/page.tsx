import type { Metadata } from "next";
import { DocumentTypesPage } from "@/features/documents/components/document-types-page";

export const metadata: Metadata = { title: "Document types" };

export default function Page() {
  return <DocumentTypesPage />;
}
