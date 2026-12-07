import type { Metadata } from "next";
import { ExpenseRequestsPage } from "@/features/expenses/components/expense-requests-page";

export const metadata: Metadata = { title: "Expense requests" };

export default function RoutePage() {
  return <ExpenseRequestsPage organization />;
}
