"use client";

import { createContext, type ReactNode, useContext, useEffect, useMemo, useState } from "react";
import { Wordmark } from "@/components/shared/wordmark";
import { LiquidWordmark } from "./liquid-wordmark";

type StageProgress = { progress: number | null; setProgress: (progress: number | null) => void };

const Context = createContext<StageProgress>({ progress: null, setProgress: () => undefined });

/** How far a demo's setup is, shared by the screen that runs it and the stage's wordmark. */
export function StageProgressProvider({ children }: { children: ReactNode }) {
  const [progress, setProgress] = useState<number | null>(null);
  const value = useMemo(() => ({ progress, setProgress }), [progress]);
  return <Context value={value}>{children}</Context>;
}

/** Shows `progress` in the wordmark while the calling screen is on the stage. */
export function useStageProgress(progress: number): void {
  const { setProgress } = useContext(Context);
  useEffect(() => {
    setProgress(progress);
  }, [progress, setProgress]);
  useEffect(() => () => setProgress(null), [setProgress]);
}

/** The stage's wordmark: liquid while a demo is set up, plain otherwise. */
export function StageWordmark() {
  const { progress } = useContext(Context);
  return progress === null ? <Wordmark signature /> : <LiquidWordmark progress={progress} />;
}
