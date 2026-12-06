import type { Metadata } from "next";
import { notFound } from "next/navigation";
import { Wordmark } from "@/components/shared/wordmark";
import { getInstance } from "@/lib/session/get-instance";

export const metadata: Metadata = { title: "This demo has ended" };

// Placeholder from WP-02; WP-21 builds this page (09-demo.md). Exists only while the demo is
// enabled (05-architecture.md WEB-12).
export default async function DemoEndedPage() {
  const instance = await getInstance();
  if (!instance.demoEnabled) {
    notFound();
  }
  return (
    <main className="flex min-h-dvh flex-col items-center justify-center gap-4 px-4 text-center">
      <Wordmark className="text-2xl" />
      <h1 className="text-2xl font-semibold">This demo has ended</h1>
      <p className="text-sm text-muted-foreground">This page is not built yet.</p>
    </main>
  );
}
