import type { Metadata } from "next";
import { ExpenseSummaryPage } from "@/features/expenses/components/expense-summary-page";

export const metadata: Metadata = { title: "Expense summary" };

export default function RoutePage() {
  return <ExpenseSummaryPage />;
}
