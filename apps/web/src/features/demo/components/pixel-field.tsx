"use client";

import { useEffect, useRef } from "react";

import { startPixelField } from "./pixel-engine";

// The field of pixels behind the feature cards (10-interface.md UI-76); pixel-engine.ts draws it.
export function PixelField({ playing }: { playing: boolean }) {
  const canvasRef = useRef<HTMLCanvasElement>(null);
  const playingRef = useRef(playing);
  const wakeRef = useRef<() => void>(() => undefined);

  useEffect(() => {
    playingRef.current = playing;
    wakeRef.current();
  }, [playing]);

  useEffect(() => {
    const canvas = canvasRef.current;
    const host = canvas?.parentElement;
    const context = canvas?.getContext("2d");
    if (canvas === null || host === null || host === undefined || !context) {
      return undefined;
    }
    const field = startPixelField(canvas, host, context, () => playingRef.current);
    wakeRef.current = field.wake;
    return () => {
      wakeRef.current = () => undefined;
      field.stop();
    };
  }, []);

  return <canvas ref={canvasRef} aria-hidden className="pixel-field" />;
}
