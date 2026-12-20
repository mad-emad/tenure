import type { Metadata } from "next";
import { redirect } from "next/navigation";
import { VisitCounter } from "@/features/demo/components/visit-counter";
import { LandingPage } from "@/features/demo/landing/page/landing-page";
import { demoVisits } from "@/lib/env";
import { homeFor, routes } from "@/lib/routes";
import { getInstance } from "@/lib/session/get-instance";
import { getSession } from "@/lib/session/get-session";

export const metadata: Metadata = { title: { absolute: "Tenure · Open-source HR" } };

// `/` (05-architecture.md WEB-10, 09-demo.md §9): the landing page while the demo is enabled,
// otherwise a redirect to setup, home or sign-in. The page says honestly what the product covers
// (DEMO-72) and carries "Try demo", which starts a demo only by its click (DEMO-01). A visitor
// inside a live demo gets "Start new demo" and "Continue current demo" instead; nothing else
// counts as a current demo.
export default async function Page() {
  const [instance, session] = await Promise.all([getInstance(), getSession()]);
  if (!instance.demoEnabled) {
    if (instance.setupRequired) {
      redirect(routes.setup);
    }
    redirect(session === null ? routes.signIn : homeFor(session));
  }
  const current = session?.organization.isDemo === true ? session : null;
  return (
    <>
      <LandingPage
        hours={instance.demoLifetimeHours}
        continueHref={current === null ? null : homeFor(current)}
      />
      {demoVisits && <VisitCounter {...demoVisits} />}
    </>
  );
}
