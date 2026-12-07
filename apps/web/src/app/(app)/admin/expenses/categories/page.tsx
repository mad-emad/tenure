import type { Metadata } from "next";
import { ExpenseCategoriesPage } from "@/features/expenses/components/expense-categories-page";

export const metadata: Metadata = { title: "Expense categories" };

export default function RoutePage() {
  return <ExpenseCategoriesPage />;
}
