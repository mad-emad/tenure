import type { Metadata } from "next";
import { PlaceholderPage } from "@/components/shared/placeholder-page";

export const metadata: Metadata = { title: "New expense request" };

export default function ExpensesNewPage() {
  return <PlaceholderPage title="New expense request" />;
}
