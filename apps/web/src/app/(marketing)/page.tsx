import { ArrowRightIcon } from "@solar-icons/react/linear/arrow-right";
import type { Metadata } from "next";
import Link from "next/link";
import { redirect } from "next/navigation";
import { Button } from "@/components/ui/button";
import { StageText } from "@/features/demo/components/stage-parts";
import { StartDemoButton } from "@/features/demo/components/start-demo-button";
import { LandingSwitcher } from "@/features/demo/landing/landing-switcher";
import { homeFor, routes } from "@/lib/routes";
import { getInstance } from "@/lib/session/get-instance";
import { getSession } from "@/lib/session/get-session";

export const metadata: Metadata = { title: { absolute: "Tenure · Open-source HR" } };

// `/` (05-architecture.md WEB-10, 09-demo.md §9): the landing page while the demo is enabled,
// otherwise a redirect to setup, home or sign-in. It stands beside the feature
// cards of its layout: an honest sentence (DEMO-72) and "Try demo", which starts a demo only by
// its click (DEMO-01). A visitor inside a live demo gets "Start new demo" and "Continue current
// demo" instead; nothing else counts as a current demo.
export default async function LandingPage() {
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
      <LandingSwitcher active="current" />
      <StageText
        title="Open-source HR for the whole company"
        lead="Leave, attendance, pay, hiring and approvals, on a server you run."
        action={
          <>
            {current === null ? (
              <StartDemoButton>Try demo</StartDemoButton>
            ) : (
              <StartDemoButton kind="startOver">Start new demo</StartDemoButton>
            )}
            {current === null ? null : (
              <Button asChild variant="outline" className="stage-action-second">
                <Link href={homeFor(current)}>
                  <ArrowRightIcon aria-hidden className="rtl:rotate-180" />
                  Continue current demo
                </Link>
              </Button>
            )}
          </>
        }
        note={`No sign-up. Deleted after ${String(instance.demoLifetimeHours)} hours.`}
      />
    </>
  );
}
