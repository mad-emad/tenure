import type { Metadata } from "next";
import { LoanDetailPage } from "@/features/compensation/components/loan-detail-page";

export const metadata: Metadata = { title: "Loan" };

export default async function LoansDetailPage({ params }: { params: Promise<{ id: string }> }) {
  const { id } = await params;
  return <LoanDetailPage id={id} />;
}
