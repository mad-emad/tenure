import type { ReactNode } from "react";
import { cn } from "@/lib/utils";

const dot = "absolute size-2 rounded-full bg-frame-dot/20";

// The framed page title (10-interface.md UI-27): a `frame` box as wide as the title, with a dot
// on each corner, 2 px outside it. Static: no hover, no transition.
export function TitleFrame({
  children,
  as: Heading = "h1",
  size = "page",
  className,
}: {
  children: ReactNode;
  as?: "h1" | "h2";
  /** `auth`: the auth card heading, `text-2xl` at every width (UI-32). */
  size?: "page" | "auth";
  className?: string;
}) {
  return (
    <div className={cn("relative mt-0.5 mb-2 w-fit max-w-full rounded-sm bg-frame p-2", className)}>
      <span aria-hidden className={cn(dot, "-start-0.5 -top-0.5")} />
      <span aria-hidden className={cn(dot, "-end-0.5 -top-0.5")} />
      <span aria-hidden className={cn(dot, "-start-0.5 -bottom-0.5")} />
      <span aria-hidden className={cn(dot, "-end-0.5 -bottom-0.5")} />
      <Heading
        className={cn(
          "text-2xl leading-none font-semibold break-words text-foreground",
          size === "page" && "md:text-3xl",
        )}
      >
        {children}
      </Heading>
    </div>
  );
}
