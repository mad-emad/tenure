import type { Metadata } from "next";
import { notFound } from "next/navigation";
import { DemoStage } from "@/features/demo/components/demo-stage";
import { DemoPage } from "@/features/demo/components/demo-page";
import { getInstance } from "@/lib/session/get-instance";

export const metadata: Metadata = { title: "Try the demo" };

// `/demo` (09-demo.md §2): exists only while the demo is enabled (05-architecture.md WEB-12).
export default async function DemoRoute() {
  const instance = await getInstance();
  if (!instance.demoEnabled) {
    notFound();
  }
  return (
    <DemoStage>
      <DemoPage lifetimeHours={instance.demoLifetimeHours} />
    </DemoStage>
  );
}
