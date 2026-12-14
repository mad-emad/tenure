import type { ReactNode } from "react";
import { ThemeToggle } from "@/components/shared/theme-toggle";
import { Wordmark } from "@/components/shared/wordmark";

// The landscape is decorative. Keeping it in the route layout leaves the form in charge
// of page height, including first-run setup, validation and password-manager autofill.
export default function AuthLayout({ children }: { children: ReactNode }) {
  return (
    <main className="daybreak-auth">
      <div className="daybreak-scene">
        <div className="daybreak-sky" aria-hidden="true">
          <div className="daybreak-haze" />
          <div className="daybreak-sun" />
          <div className="daybreak-moon" />
          <div className="daybreak-ridge" />
        </div>
        <div className="daybreak-mist" aria-hidden="true" />
        <header className="daybreak-header">
          <Wordmark signature />
          <ThemeToggle variant="auth" />
        </header>
      </div>
      <div className="daybreak-panel">{children}</div>
    </main>
  );
}
