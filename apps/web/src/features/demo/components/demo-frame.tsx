import type { ReactNode } from "react";
import { ThemeToggle } from "@/components/shared/theme-toggle";
import { Wordmark } from "@/components/shared/wordmark";

// The frame of the demo pages: the wordmark on top and the theme toggle in the corner.
export function DemoFrame({ children }: { children: ReactNode }) {
  return (
    <main className="relative flex min-h-dvh flex-col items-center gap-8 px-4 py-16">
      <div className="absolute end-4 top-4">
        <ThemeToggle variant="compact" />
      </div>
      <Wordmark className="text-2xl" />
      {children}
    </main>
  );
}
