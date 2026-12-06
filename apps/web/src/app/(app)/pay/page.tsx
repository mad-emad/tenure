import type { Metadata } from "next";
import { PlaceholderPage } from "@/components/shared/placeholder-page";

export const metadata: Metadata = { title: "My pay" };

export default function PayPage() {
  return <PlaceholderPage title="My pay" />;
}
