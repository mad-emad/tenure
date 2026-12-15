"use client";

import { PlayIcon } from "@solar-icons/react/linear/play";
import { RestartIcon } from "@solar-icons/react/linear/restart";
import { Button } from "@/components/ui/button";
import { addressLimitText } from "../demo-text";
import type { Refusal } from "../hooks/use-demo-start";
import { StageText } from "./stage-parts";

const titles: Record<Refusal, string> = {
  "demo.address_limit": "Several demos were started recently",
  "demo.busy": "Lots of demos are starting",
  "demo.capacity_reached": "Every demo workspace is in use",
};

function leadOf(refusal: Refusal, detail: string | undefined): string {
  if (refusal === "demo.address_limit") {
    return addressLimitText(detail);
  }
  return refusal === "demo.busy" ? "Try again in a few seconds." : "Try again in a few minutes.";
}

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
  const limited = refusal === "demo.address_limit";
  return (
    <section role="alert">
      <StageText
        title={titles[refusal]}
        lead={leadOf(refusal, detail)}
        action={
          <>
            {limited ? null : (
              <Button className="stage-action" onClick={onRetry}>
                <RestartIcon aria-hidden />
                Try again
              </Button>
            )}
            {canResume ? (
              <Button
                variant={limited ? "default" : "outline"}
                className={limited ? "stage-action" : "stage-action-second"}
                onClick={onResume}
              >
                <PlayIcon aria-hidden />
                Resume your demo
              </Button>
            ) : null}
          </>
        }
        note={
          refusal === "demo.capacity_reached"
            ? "Or run your own copy: docs/self-hosting.md in the repository."
            : undefined
        }
      />
    </section>
  );
}
