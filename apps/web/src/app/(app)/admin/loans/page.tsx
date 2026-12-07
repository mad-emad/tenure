import type { Metadata } from "next";
import { AdminLoansPage } from "@/features/compensation/components/admin-loans-page";

export const metadata: Metadata = { title: "Loans" };

export default function AdminLoansPageRoute() {
  return <AdminLoansPage />;
}
