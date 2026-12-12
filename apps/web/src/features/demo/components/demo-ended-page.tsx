import { StartDemoButton } from "./start-demo-button";

// `/demo/ended` (09-demo.md DEMO-27): where an ended demo's tab lands; a new demo starts only from
// the button (DEMO-01).
export function DemoEndedPage({ lifetimeHours }: { lifetimeHours: number }) {
  return (
    <section className="flex w-full max-w-md flex-col items-center gap-4 text-center">
      <h1 className="text-2xl font-semibold">This demo has ended</h1>
      <p className="text-sm text-muted-foreground">
        Demo workspaces are deleted after {lifetimeHours} hours. A new one takes a few seconds and
        has the same story.
      </p>
      <StartDemoButton>Start a new demo</StartDemoButton>
    </section>
  );
}
