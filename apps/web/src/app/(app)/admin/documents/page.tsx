import type { Metadata } from "next";
import { EmployeeDocumentsPage } from "@/features/documents/components/employee-documents-page";

export const metadata: Metadata = { title: "Employee documents" };

export default function Page() {
  return <EmployeeDocumentsPage />;
}
