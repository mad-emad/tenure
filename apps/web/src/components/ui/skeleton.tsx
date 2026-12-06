import type { ComponentProps } from "react";
import { cn } from "@/lib/utils";

// Loading placeholder: `rounded-md bg-muted`, pulsing only when motion is welcome (UI-18).
export function Skeleton({ className, ...props }: ComponentProps<"div">) {
  return (
    <div
      data-slot="skeleton"
      aria-hidden
      className={cn("rounded-md bg-muted motion-safe:animate-pulse", className)}
      {...props}
    />
  );
}
