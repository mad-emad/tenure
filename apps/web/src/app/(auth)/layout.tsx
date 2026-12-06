import type { ReactNode } from "react";
import { ThemeToggle } from "@/components/shared/theme-toggle";

// The auth screens' layout (10-interface.md UI-31): the faded grid, the compact theme toggle
// above the card at its end edge, the card centred.
export default function AuthLayout({ children }: { children: ReactNode }) {
  return (
    <main className="relative flex min-h-dvh flex-col items-center justify-center px-4 py-12">
      <div aria-hidden className="pointer-events-none absolute inset-0 auth-grid" />
      <div className="relative flex w-full max-w-sm flex-col items-end gap-4">
        <ThemeToggle variant="compact" />
        {children}
      </div>
    </main>
  );
}
