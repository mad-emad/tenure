import type { Metadata } from "next";
import { notFound } from "next/navigation";
import { isLandingDesign } from "@/features/demo/landing/designs";
import { LandingDesign } from "@/features/demo/landing/landing-design";
import { LandingSwitcher } from "@/features/demo/landing/landing-switcher";
import { homeFor } from "@/lib/routes";
import { getInstance } from "@/lib/session/get-instance";
import { getSession } from "@/lib/session/get-session";

export const metadata: Metadata = { title: { absolute: "Tenure · Open-source HR" } };

// `/landing/1` to `/landing/5`: the five candidate designs of the landing page, side by side with
// today's `/` until one is chosen. Like `/` (05-architecture.md WEB-10) they exist only while the
// demo is enabled, and carry the same actions: "Try demo", or "Start new demo" and "Continue
// current demo" for a visitor inside a live demo.
export default async function LandingDesignRoute({ params }: { params: Promise<{ id: string }> }) {
  const { id: design } = await params;
  const [instance, session] = await Promise.all([getInstance(), getSession()]);
  if (!instance.demoEnabled || !isLandingDesign(design)) {
    notFound();
  }
  const current = session?.organization.isDemo === true ? session : null;
  return (
    <>
      <LandingDesign
        design={design}
        hours={instance.demoLifetimeHours}
        continueHref={current === null ? null : homeFor(current)}
      />
      <LandingSwitcher active={design} />
    </>
  );
}
