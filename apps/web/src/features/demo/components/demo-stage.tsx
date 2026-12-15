"use client";

import { BoxIcon } from "@solar-icons/react/linear/box";
import { CalendarMarkIcon } from "@solar-icons/react/linear/calendar-mark";
import { DocumentTextIcon } from "@solar-icons/react/linear/document-text";
import { SuitcaseIcon } from "@solar-icons/react/linear/suitcase";
import { UserPlusRoundedIcon } from "@solar-icons/react/linear/user-plus-rounded";
import { UsersGroupRoundedIcon } from "@solar-icons/react/linear/users-group-rounded";
import { WalletMoneyIcon } from "@solar-icons/react/linear/wallet-money";
import { createContext, type ReactNode, useCallback, useContext, useEffect, useRef } from "react";
import { ThemeToggle } from "@/components/shared/theme-toggle";
import { Wordmark } from "@/components/shared/wordmark";

const RiseContext = createContext<(rise: number) => void>(() => undefined);

/**
 * Tells the stage how far the workspace's setup is, from 0 to 1: the scene's sun climbs with it
 * and stays where it was left, so the "ready" screen keeps the risen sun.
 */
export function useStageRise(rise: number) {
  const setRise = useContext(RiseContext);
  useEffect(() => {
    setRise(rise);
  }, [rise, setRise]);
}

// What the product covers, shown on the scene (the landing page's own sentence, DEMO-72).
const modules = [
  { icon: UsersGroupRoundedIcon, label: "People" },
  { icon: CalendarMarkIcon, label: "Attendance" },
  { icon: SuitcaseIcon, label: "Leave" },
  { icon: WalletMoneyIcon, label: "Expenses and loans" },
  { icon: BoxIcon, label: "Assets" },
  { icon: DocumentTextIcon, label: "Documents" },
  { icon: UserPlusRoundedIcon, label: "Hiring and exits" },
] as const;

// The stage of the landing page and the demo pages: the sign-in landscape with the real logo on
// it, and the page's content in the column beside it (below it on a phone). The landscape is
// decorative; the content alone decides the page's height.
export function DemoStage({ children }: { children: ReactNode }) {
  const stage = useRef<HTMLElement>(null);
  // The share goes straight to the scene's style: only the sun's transform reads it, so the
  // page's content never renders again for it.
  const setRise = useCallback((rise: number) => {
    stage.current?.style.setProperty("--rise", String(rise));
    stage.current?.setAttribute("data-rise", "");
  }, []);
  return (
    <main ref={stage} className="daybreak-auth demo-stage">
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
        <ul className="demo-stage-caption" aria-label="What Tenure covers">
          {modules.map((module, index) => (
            <li key={module.label} style={{ animationDelay: `${String(900 + index * 70)}ms` }}>
              <module.icon aria-hidden className="size-4" />
              {module.label}
            </li>
          ))}
        </ul>
      </div>
      <div className="daybreak-panel">
        <RiseContext value={setRise}>
          <div className="demo-stage-content">{children}</div>
        </RiseContext>
      </div>
    </main>
  );
}
