import type { Metadata } from "next";
import { SalaryComponentsPage } from "@/features/compensation/components/salary-components-page";

export const metadata: Metadata = { title: "Salary components" };

export default function AdminCompensationComponentsPage() {
  return <SalaryComponentsPage />;
}
