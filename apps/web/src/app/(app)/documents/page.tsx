import type { Metadata } from "next";
import { MyDocumentsPage } from "@/features/documents/components/library";

export const metadata: Metadata = { title: "Documents" };

export default function Page() {
  return <MyDocumentsPage />;
}
