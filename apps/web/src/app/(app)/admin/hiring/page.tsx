import type { Metadata } from "next";
import { HiringPage } from "@/features/hiring/components/hiring-page";

export const metadata: Metadata = { title: "Hiring" };

export default function Page() {
  return <HiringPage />;
}
