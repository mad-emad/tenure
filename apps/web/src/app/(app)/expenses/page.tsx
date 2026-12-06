import type { Metadata } from "next";
import { PlaceholderPage } from "@/components/shared/placeholder-page";

export const metadata: Metadata = { title: "My expenses" };

export default function ExpensesPage() {
  return <PlaceholderPage title="My expenses" />;
}
