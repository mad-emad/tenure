import type { Metadata } from "next";
import { PlaceholderPage } from "@/components/shared/placeholder-page";

export const metadata: Metadata = { title: "My assets" };

export default function AssetsPage() {
  return <PlaceholderPage title="My assets" />;
}
