import type { Metadata } from "next";
import { PlaceholderPage } from "@/components/shared/placeholder-page";

export const metadata: Metadata = { title: "My loans" };

export default function LoansPage() {
  return <PlaceholderPage title="My loans" />;
}
