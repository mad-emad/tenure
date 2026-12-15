import type { Metadata } from "next";
import { notFound } from "next/navigation";
import { DemoEndedPage } from "@/features/demo/components/demo-ended-page";
import { DemoStage } from "@/features/demo/components/demo-stage";
import { getInstance } from "@/lib/session/get-instance";

export const metadata: Metadata = { title: "This demo has ended" };

// `/demo/ended` (09-demo.md DEMO-27): exists only while the demo is enabled (WEB-12).
export default async function DemoEndedRoute() {
  const instance = await getInstance();
  if (!instance.demoEnabled) {
    notFound();
  }
  return (
    <DemoStage>
      <DemoEndedPage lifetimeHours={instance.demoLifetimeHours} />
    </DemoStage>
  );
}
