import { HourglassIcon } from "@solar-icons/react/linear/hourglass";
import { demoFacts } from "../demo-facts";
import { Arrive, Eyebrow, StageFacts } from "./stage-parts";
import { StartDemoButton } from "./start-demo-button";

// `/demo/ended` (09-demo.md DEMO-27): where an ended demo's tab lands; a new demo starts only from
// the button (DEMO-01).
export function DemoEndedPage({ lifetimeHours }: { lifetimeHours: number }) {
  return (
    <>
      <Arrive order={0}>
        <Eyebrow icon={HourglassIcon}>Demo ended</Eyebrow>
      </Arrive>
      <Arrive order={1} className="flex flex-col gap-4">
        <h1>This demo has ended</h1>
        <p className="text-base text-pretty text-muted-foreground">
          Demo workspaces are deleted after {lifetimeHours} hours. A new one takes a few seconds and
          has the same story.
        </p>
      </Arrive>
      <Arrive order={2}>
        <StartDemoButton>Start a new demo</StartDemoButton>
      </Arrive>
      <Arrive order={3}>
        <StageFacts facts={demoFacts(lifetimeHours)} />
      </Arrive>
    </>
  );
}
