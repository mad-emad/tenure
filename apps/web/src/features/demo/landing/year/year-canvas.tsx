"use client";

import { useEffect, useRef, useState } from "react";
import { cn } from "@/lib/utils";
import { cellAt, layoutYear, paintYear, type YearFocus, type YearLayout } from "./year-draw";
import { buildYear, describeDay, type YearModel } from "./year-model";
import styles from "./year.module.css";

const legend: { key: Exclude<YearFocus, null>; label: string }[] = [
  { key: "work", label: "Worked" },
  { key: "annual", label: "Annual leave" },
  { key: "sick", label: "Sick leave" },
  { key: "holiday", label: "Public holiday" },
  { key: "joined", label: "First day" },
];

type Tip = { x: number; y: number; name: string; title: string; text: string };

const revealMs = 1500;
const easeOut = (value: number): number => 1 - (1 - value) ** 3;

/** The colours and the face of the picture, as the page's styles set them. */
function paletteOf(canvas: HTMLCanvasElement) {
  const style = getComputedStyle(canvas);
  const read = (name: string): string => style.getPropertyValue(name).trim();
  return {
    work: read("--y-work"),
    ahead: read("--y-ahead"),
    annual: read("--y-annual"),
    sick: read("--y-sick"),
    holiday: read("--y-holiday"),
    join: read("--y-join"),
    ink: read("--y-ink"),
    text: read("--y-soft"),
    line: read("--y-line"),
    font: style.fontFamily,
  };
}

type Scene = { model: YearModel; layout: YearLayout; reveal: number; focus: YearFocus };

function paintScene(canvas: HTMLCanvasElement, scene: Scene): void {
  const context = canvas.getContext("2d");
  const width = canvas.parentElement?.clientWidth ?? 0;
  if (context === null || width === 0) {
    return;
  }
  const layout = layoutYear(width, scene.model);
  const ratio = window.devicePixelRatio;
  if (canvas.width !== Math.round(layout.width * ratio)) {
    canvas.width = Math.round(layout.width * ratio);
    canvas.height = Math.round(layout.height * ratio);
    canvas.style.height = `${String(layout.height)}px`;
  }
  scene.layout = layout;
  context.setTransform(ratio, 0, 0, ratio, 0, 0);
  paintYear({ ...scene, context, palette: paletteOf(canvas) });
}

/** What the cell under the pointer says, placed beside it and kept inside the picture. */
function tipAt(canvas: HTMLCanvasElement, scene: Scene, event: PointerEvent): Tip | null {
  const box = canvas.getBoundingClientRect();
  const point = { x: event.clientX - box.left, y: event.clientY - box.top };
  const cell = cellAt(scene.layout, scene.model, point);
  if (cell === null) {
    return null;
  }
  const row = scene.model.rows[cell.row];
  const kind = row?.days[cell.day];
  const text = describeDay(scene.model, cell.row, cell.day);
  if (row === undefined || text === null || kind === "none") {
    return null;
  }
  const x = Math.min(Math.max(point.x, 104), box.width - 104);
  return { x, y: point.y, name: row.person.name, title: row.person.title, text };
}

// Sets the picture up once: builds the year, wipes it in, and repaints when the page's width or
// theme changes. The scene lives outside React's state, so a repaint never renders the page.
function useYearScene(onTip: (tip: Tip | null) => void) {
  const canvasRef = useRef<HTMLCanvasElement>(null);
  const sceneRef = useRef<Scene | null>(null);

  useEffect(() => {
    const canvas = canvasRef.current;
    if (canvas === null) {
      return undefined;
    }
    const model = buildYear(new Date());
    const still = window.matchMedia("(prefers-reduced-motion: reduce)").matches;
    const scene: Scene = {
      model,
      layout: layoutYear(canvas.parentElement?.clientWidth ?? 0, model),
      reveal: still ? 1 : 0,
      focus: null,
    };
    sceneRef.current = scene;
    const paint = () => paintScene(canvas, scene);
    let frame = 0;
    const started = performance.now();
    const step = (time: number) => {
      scene.reveal = still ? 1 : easeOut(Math.min(1, (time - started) / revealMs));
      paint();
      if (scene.reveal < 1) {
        frame = requestAnimationFrame(step);
      }
    };
    frame = requestAnimationFrame(step);
    const resized = new ResizeObserver(paint);
    resized.observe(canvas.parentElement ?? canvas);
    const themed = new MutationObserver(paint);
    themed.observe(document.documentElement, { attributes: true, attributeFilter: ["class"] });
    const move = (event: PointerEvent) => onTip(tipAt(canvas, scene, event));
    const leave = () => onTip(null);
    canvas.addEventListener("pointermove", move);
    canvas.addEventListener("pointerdown", move);
    canvas.addEventListener("pointerleave", leave);
    return () => {
      cancelAnimationFrame(frame);
      resized.disconnect();
      themed.disconnect();
      canvas.removeEventListener("pointermove", move);
      canvas.removeEventListener("pointerdown", move);
      canvas.removeEventListener("pointerleave", leave);
    };
  }, [onTip]);

  const setFocus = (focus: YearFocus) => {
    const canvas = canvasRef.current;
    const scene = sceneRef.current;
    if (canvas !== null && scene !== null) {
      scene.focus = focus;
      paintScene(canvas, scene);
    }
  };
  return { canvasRef, setFocus };
}

/** The made-up year, with a legend whose entries light up their days. */
export function YearCanvas() {
  const [tip, setTip] = useState<Tip | null>(null);
  const [focus, setFocus] = useState<YearFocus>(null);
  const { canvasRef, setFocus: paintFocus } = useYearScene(setTip);
  const choose = (key: YearFocus) => {
    const next = focus === key ? null : key;
    setFocus(next);
    paintFocus(next);
  };
  return (
    <div className={styles.picture}>
      <ul className={styles.legend}>
        {legend.map(({ key, label }) => (
          <li key={key}>
            <button
              type="button"
              aria-pressed={focus === key}
              className={cn(styles.key, focus !== null && focus !== key && styles.keyDim)}
              data-kind={key}
              onClick={() => choose(key)}
            >
              {label}
            </button>
          </li>
        ))}
      </ul>
      <div className={styles.frame}>
        <canvas ref={canvasRef} className={styles.canvas} aria-hidden />
        <p className="sr-only">
          A made-up year for the demo&rsquo;s 56 people: worked days, leave, sick days, public
          holidays and first days.
        </p>
        {tip === null ? null : (
          <div className={styles.tip} style={{ left: tip.x, top: tip.y }}>
            <span className={styles.tipName}>{tip.name}</span>
            <span>{tip.title}</span>
            <span className={styles.tipDay}>{tip.text}</span>
          </div>
        )}
      </div>
    </div>
  );
}
