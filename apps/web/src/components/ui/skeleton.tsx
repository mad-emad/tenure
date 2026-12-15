import type { ComponentProps } from "react";
import { cn } from "@/lib/utils";

// Loading placeholder: `rounded-md bg-muted`, pulsing only when motion is welcome (UI-18). A
// block-level span, so it may also stand in for words inside a paragraph.
export function Skeleton({ className, ...props }: ComponentProps<"span">) {
  return (
    <span
      data-slot="skeleton"
      aria-hidden
      className={cn("block rounded-md bg-muted motion-safe:animate-pulse", className)}
      {...props}
    />
  );
}
