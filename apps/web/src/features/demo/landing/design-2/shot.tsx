import type { CSSProperties } from "react";
import { cn } from "@/lib/utils";
import { type Box, type ScreenName, screens, screenSize } from "./shots";
import styles from "./shot.module.css";

type Pair = { name: ScreenName; alt: string; eager?: boolean };

// One screen in both themes; the stylesheet shows the file that matches the page.
function Pictures({ name, alt, eager = false }: Pair) {
  const { light, dark } = screens[name];
  return (
    <>
      <img
        className={styles.day}
        src={light.src}
        width={light.width}
        height={light.height}
        alt={alt}
        loading={eager ? "eager" : "lazy"}
        decoding="async"
      />
      <img
        className={styles.night}
        src={dark.src}
        width={dark.width}
        height={dark.height}
        alt={alt}
        loading="lazy"
        decoding="async"
      />
    </>
  );
}

/** A whole screen of the product, at whatever width its place gives it. */
export function Screen({ className, ...pair }: Pair & { className?: string }) {
  return (
    <div className={cn(styles.screen, className)}>
      <Pictures {...pair} />
    </div>
  );
}

// Custom properties are not in React's style type, so they are named by this one.
type Vars = CSSProperties & Record<`--${string}`, number>;

const vars = (prefix: string, box: Box): Vars => ({
  [`--${prefix}x`]: box.x,
  [`--${prefix}y`]: box.y,
  [`--${prefix}w`]: box.width,
  [`--${prefix}h`]: box.height,
});

/**
 * A window onto one part of a screen: `focus` is the rectangle of the file that fills the window
 * (and gives it its shape), `narrow` the smaller rectangle a phone looks at instead, and `mark`
 * the one thing in view that the words beside it are about.
 */
export function View({
  focus,
  narrow = focus,
  mark,
  className,
  ...pair
}: Pair & { focus: Box; narrow?: Box; mark?: Box; className?: string }) {
  const style: Vars = {
    ...vars("f", focus),
    ...vars("n", narrow),
    ...(mark === undefined ? {} : vars("m", mark)),
    "--sw": screenSize.width,
    "--sh": screenSize.height,
  };
  return (
    <div className={cn(styles.view, className)} style={style}>
      <Pictures {...pair} />
      {mark === undefined ? null : <span className={styles.mark} aria-hidden />}
    </div>
  );
}
