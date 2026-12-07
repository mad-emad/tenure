import type { Metadata } from "next";
import { ExpenseDetailPage } from "@/features/expenses/components/expense-detail-page";

export const metadata: Metadata = { title: "Expense request" };

export default async function RoutePage({ params }: { params: Promise<{ id: string }> }) {
  const { id } = await params;
  return <ExpenseDetailPage id={id} />;
}
