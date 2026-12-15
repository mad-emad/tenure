import { StarsMinimalisticIcon } from "@solar-icons/react/linear/stars-minimalistic";
import { ArrowRightIcon } from "@solar-icons/react/linear/arrow-right";
import type { Metadata } from "next";
import Link from "next/link";
import { redirect } from "next/navigation";
import { Button } from "@/components/ui/button";
import { demoFacts } from "@/features/demo/demo-facts";
import { DemoStage } from "@/features/demo/components/demo-stage";
import { Arrive, Eyebrow, StageFacts } from "@/features/demo/components/stage-parts";
import { StartDemoButton } from "@/features/demo/components/start-demo-button";
import { homeFor, routes } from "@/lib/routes";
import { getInstance } from "@/lib/session/get-instance";
import { getSession } from "@/lib/session/get-session";

export const metadata: Metadata = { title: { absolute: "Tenure · Open-source HR" } };

// `/` (05-architecture.md WEB-10, 09-demo.md §9): the landing page while the demo is enabled,
// otherwise a redirect to setup, home or sign-in. It stands on the demo's stage: the logo on the
// landscape, an honest sentence (DEMO-72), "Try demo", which starts a demo only by its click
// (DEMO-01), and what a demo is in three lines.
export default async function LandingPage() {
  const [instance, session] = await Promise.all([getInstance(), getSession()]);
  if (!instance.demoEnabled) {
    if (instance.setupRequired) {
      redirect(routes.setup);
    }
    redirect(session === null ? routes.signIn : homeFor(session));
  }
  return (
    <DemoStage>
      <Arrive order={0}>
        <Eyebrow icon={StarsMinimalisticIcon}>Open-source HR</Eyebrow>
      </Arrive>
      <Arrive order={1} className="flex flex-col gap-4">
        <h1>An open-source HR system for one organization.</h1>
        <p className="text-base text-pretty text-muted-foreground">
          People, attendance, leave, expense and loan requests, assets, documents, hiring and exits,
          with approvals. Try it in a private workspace of a made-up company; it is deleted after{" "}
          {instance.demoLifetimeHours} hours.
        </p>
      </Arrive>
      <Arrive order={2} className="flex flex-wrap gap-2">
        <StartDemoButton>Try demo</StartDemoButton>
        {session === null ? null : (
          <Button asChild variant="outline">
            <Link href={homeFor(session)}>
              <ArrowRightIcon aria-hidden className="rtl:rotate-180" />
              Continue
            </Link>
          </Button>
        )}
      </Arrive>
      <Arrive order={3}>
        <StageFacts facts={demoFacts(instance.demoLifetimeHours)} />
      </Arrive>
    </DemoStage>
  );
}
