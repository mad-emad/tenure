import type { Metadata } from "next";
import { PayStructuresPage } from "@/features/compensation/components/pay-structures-page";

export const metadata: Metadata = { title: "Compensation" };

export default function AdminCompensationPage() {
  return <PayStructuresPage />;
}
