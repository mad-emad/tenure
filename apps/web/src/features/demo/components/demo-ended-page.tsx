import { StageText } from "./stage-parts";
import { StartDemoButton } from "./start-demo-button";

// `/demo/ended` (09-demo.md DEMO-27): where an ended demo's tab lands; a new demo starts only from
// the button (DEMO-01).
export function DemoEndedPage({ lifetimeHours }: { lifetimeHours: number }) {
  return (
    <StageText
      title="This demo has ended"
      lead={`Demo workspaces are deleted after ${String(lifetimeHours)} hours.`}
      action={<StartDemoButton>Start a new demo</StartDemoButton>}
    />
  );
}
