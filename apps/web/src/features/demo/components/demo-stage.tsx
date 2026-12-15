import type { ReactNode } from "react";
import { ThemeToggle } from "@/components/shared/theme-toggle";
import { Wordmark } from "@/components/shared/wordmark";
import { FeatureDeck } from "./feature-deck";

// The layout of the landing page and the demo pages (stage.css, 10-interface.md UI-76): the auth
// pages' column, with the features beside it. It is the layout of these routes, so the deck keeps
// going while the screens change.
export function DemoStage({ children }: { children: ReactNode }) {
  return (
    <main className="daybreak-auth stage">
      <div className="stage-column">
        <header className="stage-header">
          <Wordmark signature />
          <ThemeToggle variant="compact" />
        </header>
        <div className="daybreak-panel">{children}</div>
      </div>
      <FeatureDeck />
    </main>
  );
}
