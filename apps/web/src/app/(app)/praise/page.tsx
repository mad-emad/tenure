import type { Metadata } from "next";
import { PraisePage } from "@/features/praise/components/praise-page";

export const metadata: Metadata = { title: "Praise" };

export default function PraiseRoutePage() {
  return <PraisePage />;
}
