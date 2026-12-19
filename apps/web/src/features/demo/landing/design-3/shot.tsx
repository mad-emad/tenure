import type { CSSProperties } from "react";
import { cn } from "@/lib/utils";
import styles from "./shot.module.css";
import type { Region, Screen } from "./shots";

type Vars = CSSProperties & Record<`--${string}`, string>;

// A region as the three numbers the CSS needs: how many times wider than the frame the picture
// is drawn, and how far it is pulled to the left and up, in percent of the picture itself.
function place(prefix: string, { x, y, width }: Region, screen: Screen): Vars {
  return {
    [`--${prefix}zoom`]: (screen.light.width / width).toFixed(4),
    [`--${prefix}left`]: ((x / screen.light.width) * 100).toFixed(3),
    [`--${prefix}top`]: ((y / screen.light.height) * 100).toFixed(3),
  };
}

/**
 * A real screen of the product, or a part of it, in a frame whose shape the caller's class gives.
 * The light or the dark capture shows with the theme; `narrow` is the part a phone shows instead,
 * so the words in it stay readable.
 */
export function Shot({
  screen,
  alt,
  region,
  narrow,
  eager = false,
  className,
}: {
  screen: Screen;
  alt: string;
  region: Region;
  narrow?: Region;
  eager?: boolean;
  className?: string;
}) {
  const style: Vars = {
    ...place("", region, screen),
    ...place("narrow-", narrow ?? region, screen),
  };
  const loading = eager ? "eager" : "lazy";
  return (
    <span className={cn(styles.shot, className)} style={style}>
      <img
        className="block dark:hidden"
        src={screen.light.src}
        width={screen.light.width}
        height={screen.light.height}
        alt={alt}
        loading={loading}
        decoding="async"
      />
      <img
        className="hidden dark:block"
        src={screen.dark.src}
        width={screen.dark.width}
        height={screen.dark.height}
        alt={alt}
        loading={loading}
        decoding="async"
      />
    </span>
  );
}
