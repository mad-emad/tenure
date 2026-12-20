import type { ReactNode } from "react";
import { DemoStage } from "@/features/demo/components/demo-stage";
import { VisitCounter } from "@/features/demo/components/visit-counter";
import { demoVisits } from "@/lib/env";

// The demo pages share one stage, so the landscape stays in place while the screens change
// (10-interface.md UI-76).
export default function MarketingLayout({ children }: { children: ReactNode }) {
  return (
    <>
      <DemoStage>{children}</DemoStage>
      {demoVisits && <VisitCounter {...demoVisits} />}
    </>
  );
}
