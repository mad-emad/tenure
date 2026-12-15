import type { Route } from "next";
import Link from "next/link";
import type { ComponentProps } from "react";
import { cn } from "@/lib/utils";

// The card used inside the app (10-interface.md section 5): a quiet filled surface with no
// outline and no shadow, `rounded-xl`, its own padding (16 px, 24 px from `md`) and 16 px between
// its parts (UI-15). A `flush` card has no padding, for a list or a table that runs to its edges.
// Titled cards are `SectionCard` (components/shared).
export function Card({
  className,
  flush = false,
  ...props
}: ComponentProps<"div"> & { flush?: boolean }) {
  return (
    <div
      data-slot="card"
      className={cn(
        "flex min-w-0 flex-col gap-4 rounded-xl bg-card text-card-foreground",
        !flush && "p-4 md:p-6",
        className,
      )}
      {...props}
    />
  );
}

// The `interactive` card: the whole card is one link (10-interface.md section 5).
export function CardLink({
  href,
  className,
  ...props
}: Omit<ComponentProps<typeof Link>, "href"> & { href: Route }) {
  return (
    <Link
      href={href}
      data-slot="card"
      className={cn(
        "flex min-w-0 flex-col gap-4 rounded-xl bg-card p-4 text-card-foreground transition-colors duration-150 ease-out outline-none hover:bg-muted focus-visible:ring-2 focus-visible:ring-ring focus-visible:ring-offset-2 focus-visible:ring-offset-background md:p-6",
        className,
      )}
      {...props}
    />
  );
}
