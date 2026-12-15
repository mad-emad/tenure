import type { ReactNode } from "react";
import { DemoStage } from "@/features/demo/components/demo-stage";

// The landing page and the demo pages share one stage, so the landscape stays in place while the
// screens change (09-demo.md §9).
export default function MarketingLayout({ children }: { children: ReactNode }) {
  return <DemoStage>{children}</DemoStage>;
}
