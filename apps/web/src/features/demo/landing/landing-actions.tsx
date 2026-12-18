"use client";

import { ArrowRightIcon } from "@solar-icons/react/linear/arrow-right";
import { PlayIcon } from "@solar-icons/react/linear/play";
import type { Route } from "next";
import Link from "next/link";
import { useRouter } from "next/navigation";
import { routes } from "@/lib/routes";
import { requestStart } from "../demo-storage";

// The landing page's actions in a design's own dress (09-demo.md §9, DEMO-01): "Try demo" leaves
// the one-time flag and opens `/demo`; a visitor inside a live demo gets "Start new demo" and
// "Continue current demo" instead. Each design passes the classes of its buttons.
export function LandingActions({
  continueHref,
  primaryClassName,
  secondaryClassName,
}: {
  continueHref: Route | null;
  primaryClassName: string | undefined;
  secondaryClassName: string | undefined;
}) {
  const router = useRouter();
  const inDemo = continueHref !== null;
  return (
    <>
      <button
        type="button"
        className={primaryClassName}
        onClick={() => {
          requestStart(inDemo ? "startOver" : "start");
          router.push(routes.demo);
        }}
      >
        <PlayIcon aria-hidden />
        {inDemo ? "Start new demo" : "Try demo"}
      </button>
      {inDemo ? (
        <Link href={continueHref} className={secondaryClassName}>
          <ArrowRightIcon aria-hidden className="rtl:rotate-180" />
          Continue current demo
        </Link>
      ) : null}
    </>
  );
}

/** The quiet line under the actions. */
export function demoNote(hours: number): string {
  return `No sign-up. Deleted after ${String(hours)} hours.`;
}
