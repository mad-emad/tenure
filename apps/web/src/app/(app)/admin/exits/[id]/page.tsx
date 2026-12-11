import type { Metadata } from "next";
import { AdminExit } from "@/features/exits/components/exit-pages";

export const metadata: Metadata = { title: "Exit" };

export default async function Page({ params }: { params: Promise<{ id: string }> }) {
  return <AdminExit id={(await params).id} />;
}
