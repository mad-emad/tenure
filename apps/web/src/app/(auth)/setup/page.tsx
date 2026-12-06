import type { Metadata } from "next";
import { notFound } from "next/navigation";
import { SetupCard } from "@/features/setup/components/setup-card";
import { getInstance } from "@/lib/session/get-instance";

export const metadata: Metadata = { title: "Set up Tenure" };

// Exists only while setup is open (WEB-11, HOST-51).
export default async function SetupPage() {
  const instance = await getInstance();
  if (!instance.setupRequired) {
    notFound();
  }
  return <SetupCard />;
}
