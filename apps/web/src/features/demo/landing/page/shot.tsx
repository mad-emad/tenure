import type { CSSProperties, ReactNode } from "react";
import { cn } from "@/lib/utils";
import { type Region, type ShotName, shots } from "./shots";
import styles from "./shot.module.css";

// Every screen is 1920 x 1200.
const sheet = { width: 1920, height: 1200 };

/** The CSS variables that put a region of a screen behind a frame of the region's own shape. */
export function regionStyle([x, y, width, height]: Region): CSSProperties {
  const style: CSSProperties = {};
  // Custom properties are not in React's style type, so they are added to a typed object.
  Object.assign(style, {
    "--cx": x / sheet.width,
    "--cy": y / sheet.height,
    "--cw": width / sheet.width,
    "--ratio": width / height,
  });
  return style;
}

function percent(value: number): string {
  return `${(value * 100).toFixed(3)}%`;
}

/** Where a smaller region sits inside the region a crop shows, as the crop's own percentages. */
function within(outer: Region, inner: Region): CSSProperties {
  return {
    insetInlineStart: percent((inner[0] - outer[0]) / outer[2]),
    insetBlockStart: percent((inner[1] - outer[1]) / outer[3]),
    inlineSize: percent(inner[2] / outer[2]),
    blockSize: percent(inner[3] / outer[3]),
  };
}

/**
 * One real screen, as two pictures: the light one and the dark one, of which the theme shows one.
 * Only the opening's screen loads eagerly.
 */
export function ShotPair({ name, eager = false }: { name: ShotName; eager?: boolean }) {
  const { light, dark, alt } = shots[name];
  const loading = eager ? "eager" : "lazy";
  return (
    <>
      <img
        className={styles.light}
        src={light.src}
        alt={alt}
        width={sheet.width}
        height={sheet.height}
        loading={loading}
        decoding="async"
        draggable={false}
      />
      <img
        className={styles.dark}
        src={dark.src}
        alt={alt}
        width={sheet.width}
        height={sheet.height}
        loading={loading}
        decoding="async"
        draggable={false}
      />
    </>
  );
}

/**
 * A part of a real screen, close enough to read. `mark` rings one row or card inside it; `children`
 * are laid over the picture.
 */
export function Crop({
  name,
  region,
  mark,
  className,
  children,
}: {
  name: ShotName;
  region: Region;
  mark?: Region;
  className?: string;
  children?: ReactNode;
}) {
  return (
    <div className={cn(styles.crop, className)} style={regionStyle(region)}>
      <ShotPair name={name} />
      {mark === undefined ? null : (
        <span aria-hidden data-mark className={styles.mark} style={within(region, mark)} />
      )}
      {children}
    </div>
  );
}
