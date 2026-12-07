import type { Metadata } from "next";
import { ExpenseFormPage } from "@/features/expenses/components/expense-form-page";

export const metadata: Metadata = { title: "New expense request" };

export default function RoutePage() {
  return <ExpenseFormPage />;
}
