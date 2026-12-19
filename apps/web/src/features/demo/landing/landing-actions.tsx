"use client";

import { ArrowRightIcon } from "@solar-icons/react/linear/arrow-right";
import { PlayIcon } from "@solar-icons/react/linear/play";
import type { Route } from "next";
import Link from "next/link";
import { useRouter } from "next/navigation";
import { Button } from "@/components/ui/button";
import { routes } from "@/lib/routes";
import { requestStart } from "../demo-storage";

// The landing page's actions (09-demo.md §9, DEMO-01), as the product's own button: "Try demo"
// leaves the one-time flag and opens `/demo`; a visitor inside a live demo gets "Start new demo"
// and "Continue current demo" instead. A design passes layout classes only (width, alignment).
export function LandingActions({
  continueHref,
  className,
}: {
  continueHref: Route | null;
  className?: string;
}) {
  const router = useRouter();
  const inDemo = continueHref !== null;
  return (
    <>
      <Button
        className={className}
        onClick={() => {
          requestStart(inDemo ? "startOver" : "start");
          router.push(routes.demo);
        }}
      >
        <PlayIcon aria-hidden />
        {inDemo ? "Start new demo" : "Try demo"}
      </Button>
      {inDemo ? (
        <Button asChild variant="outline" className={className}>
          <Link href={continueHref}>
            <ArrowRightIcon aria-hidden className="rtl:rotate-180" />
            Continue current demo
          </Link>
        </Button>
      ) : null}
    </>
  );
}
