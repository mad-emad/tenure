"use client";

import { HourglassIcon } from "@solar-icons/react/linear/hourglass";
import { RestartIcon } from "@solar-icons/react/linear/restart";
import { PlayIcon } from "@solar-icons/react/linear/play";
import { Button } from "@/components/ui/button";
import { addressLimitText } from "../demo-text";
import { Eyebrow } from "./stage-parts";
import type { Refusal } from "../hooks/use-demo-start";

const titles: Record<Refusal, string> = {
  "demo.address_limit": "Several demos were started recently",
  "demo.busy": "Lots of demos are starting",
  "demo.capacity_reached": "Every demo workspace is in use",
};

// The limits' pages (09-demo.md §7): not errors, but what to do next. The address limit offers
// "Resume your demo" when this browser still has a live one (DEMO-50); busy offers "Try again"
// with the same key (DEMO-52); the cap points to the self-hosting guide (DEMO-51).
export function RefusalScreen({
  refusal,
  detail,
  canResume,
  onResume,
  onRetry,
}: {
  refusal: Refusal;
  detail: string | undefined;
  canResume: boolean;
  onResume: () => void;
  onRetry: () => void;
}) {
  return (
    <section className="flex flex-col gap-4" role="alert">
      <Eyebrow icon={HourglassIcon}>Please wait</Eyebrow>
      <h1>{titles[refusal]}</h1>
      {refusal === "demo.address_limit" ? (
        <p className="text-base text-pretty text-muted-foreground">{addressLimitText(detail)}</p>
      ) : null}
      {refusal === "demo.busy" ? (
        <p className="text-base text-pretty text-muted-foreground">
          Lots of people are starting demos right now. Try again in a few seconds.
        </p>
      ) : null}
      {refusal === "demo.capacity_reached" ? (
        <>
          <p className="text-base text-pretty text-muted-foreground">
            Every demo workspace is in use right now. New ones open up as older ones are deleted.
            Try again in a few minutes.
          </p>
          <p className="text-base text-pretty text-muted-foreground">
            You can also run your own copy of Tenure: the self-hosting guide is in the repository,
            in docs/self-hosting.md.
          </p>
        </>
      ) : null}
      <div className="flex flex-wrap gap-2 pt-2">
        {refusal === "demo.address_limit" ? null : (
          <Button onClick={onRetry}>
            <RestartIcon aria-hidden />
            Try again
          </Button>
        )}
        {canResume ? (
          <Button
            variant={refusal === "demo.address_limit" ? "default" : "outline"}
            onClick={onResume}
          >
            <PlayIcon aria-hidden />
            Resume your demo
          </Button>
        ) : null}
      </div>
    </section>
  );
}
