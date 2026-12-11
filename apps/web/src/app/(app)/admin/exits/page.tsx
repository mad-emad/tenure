import type { Metadata } from "next";
import { AdminExits } from "@/features/exits/components/exit-pages";

export const metadata: Metadata = { title: "Exits" };

export default function Page() {
  return <AdminExits />;
}
