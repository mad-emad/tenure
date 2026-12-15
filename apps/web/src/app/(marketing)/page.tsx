import { ArrowRightIcon } from "@solar-icons/react/linear/arrow-right";
import type { Metadata } from "next";
import Link from "next/link";
import { redirect } from "next/navigation";
import { Button } from "@/components/ui/button";
import { StageText } from "@/features/demo/components/stage-parts";
import { StartDemoButton } from "@/features/demo/components/start-demo-button";
import { homeFor, routes } from "@/lib/routes";
import { getInstance } from "@/lib/session/get-instance";
import { getSession } from "@/lib/session/get-session";

export const metadata: Metadata = { title: { absolute: "Tenure · Open-source HR" } };

// `/` (05-architecture.md WEB-10, 09-demo.md §9): the landing page while the demo is enabled,
// otherwise a redirect to setup, home or sign-in. It stands beside the feature
// cards of its layout: an honest sentence (DEMO-72) and "Try demo", which starts a demo only by
// its click (DEMO-01).
export default async function LandingPage() {
  const [instance, session] = await Promise.all([getInstance(), getSession()]);
  if (!instance.demoEnabled) {
    if (instance.setupRequired) {
      redirect(routes.setup);
    }
    redirect(session === null ? routes.signIn : homeFor(session));
  }
  return (
    <StageText
      title="Open-source HR for the whole company"
      lead="Leave, attendance, pay, hiring and approvals, on a server you run."
      action={
        <>
          <StartDemoButton>Try demo</StartDemoButton>
          {session === null ? null : (
            <Button asChild variant="outline" className="stage-action-second">
              <Link href={homeFor(session)}>
                <ArrowRightIcon aria-hidden className="rtl:rotate-180" />
                Continue
              </Link>
            </Button>
          )}
        </>
      }
      note={`No sign-up. Deleted after ${String(instance.demoLifetimeHours)} hours.`}
    />
  );
}
