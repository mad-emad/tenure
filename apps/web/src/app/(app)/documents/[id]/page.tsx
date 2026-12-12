import type { Metadata } from "next";
import { DocumentDetailPage } from "@/features/documents/components/document-detail-page";

export const metadata: Metadata = { title: "Document" };

export default async function Page({ params }: { params: Promise<{ id: string }> }) {
  return <DocumentDetailPage id={(await params).id} />;
}
