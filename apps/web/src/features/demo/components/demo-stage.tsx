import type { ReactNode } from "react";
import { ThemeToggle } from "@/components/shared/theme-toggle";
import { FeatureDeck } from "./feature-deck";
import { GitHubLink } from "./github-link";
import { StageProgressProvider, StageWordmark } from "./stage-progress";

// The layout of the landing page and the demo pages (stage.css, 10-interface.md UI-76): the auth
// pages' column, with the features beside it. It is the layout of these routes, so the deck keeps
// going while the screens change, and the wordmark can fill while a demo is set up.
export function DemoStage({ children }: { children: ReactNode }) {
  return (
    <StageProgressProvider>
      <main className="daybreak-auth stage">
        <div className="stage-column">
          <header className="stage-header">
            <StageWordmark />
            <div className="flex items-center gap-1">
              <GitHubLink />
              <ThemeToggle variant="compact" />
            </div>
          </header>
          <div className="daybreak-panel">{children}</div>
        </div>
        <FeatureDeck />
      </main>
    </StageProgressProvider>
  );
}
