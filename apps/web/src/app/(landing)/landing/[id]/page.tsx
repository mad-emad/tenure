import type { Metadata } from "next";
import { notFound } from "next/navigation";
import type { ReactNode } from "react";
import {
  isLandingDesign,
  type LandingDesignId,
  type LandingProps,
} from "@/features/demo/landing/designs";
import { LandingSwitcher } from "@/features/demo/landing/landing-switcher";
import { homeFor } from "@/lib/routes";
import { getInstance } from "@/lib/session/get-instance";
import { getSession } from "@/lib/session/get-session";

export const metadata: Metadata = { title: { absolute: "Tenure · Open-source HR" } };

// Each design is loaded on its own, so a page asks only for the code of the design it shows.
const designs: Record<LandingDesignId, () => Promise<(props: LandingProps) => ReactNode>> = {
  "1": async () => (await import("@/features/demo/landing/design-1/design-1")).Design1,
  "2": async () => (await import("@/features/demo/landing/design-2/design-2")).Design2,
  "3": async () => (await import("@/features/demo/landing/design-3/design-3")).Design3,
};

// `/landing/1` to `/landing/3`: the three candidate landing pages, side by side with today's `/`
// until one is chosen. Like `/` (05-architecture.md WEB-10) they exist only while the demo is
// enabled, and carry the same actions: "Try demo", or "Start new demo" and "Continue current
// demo" for a visitor inside a live demo.
export default async function LandingDesignRoute({ params }: { params: Promise<{ id: string }> }) {
  const { id: design } = await params;
  const [instance, session] = await Promise.all([getInstance(), getSession()]);
  if (!instance.demoEnabled || !isLandingDesign(design)) {
    notFound();
  }
  const Design = await designs[design]();
  const current = session?.organization.isDemo === true ? session : null;
  return (
    <>
      <Design
        hours={instance.demoLifetimeHours}
        continueHref={current === null ? null : homeFor(current)}
      />
      <LandingSwitcher active={design} />
    </>
  );
}
