import type { Metadata } from "next";
import { EmployeeImportPage } from "@/features/people/components/employee-import-page";

export const metadata: Metadata = { title: "Import people" };

export default function Page() {
  return <EmployeeImportPage />;
}
