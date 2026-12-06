import type { Metadata } from "next";
import { PlaceholderPage } from "@/components/shared/placeholder-page";

export const metadata: Metadata = { title: "My resignation" };

export default function ExitPage() {
  return <PlaceholderPage title="My resignation" />;
}
