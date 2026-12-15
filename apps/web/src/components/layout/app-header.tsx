"use client";

import { type ReactNode, useEffect, useState } from "react";
import Link from "next/link";
import { Wordmark } from "@/components/shared/wordmark";
import { SidebarTrigger } from "@/components/ui/sidebar";
import { routes } from "@/lib/routes";
import { cn } from "@/lib/utils";

// The phone header (10-interface.md UI-53): only below `md`, where the sidebar is a sheet, it
// holds the button that opens it, the Tenure mark and, at the end edge, an optional action (the
// demo's "View as"); once the page has scrolled it gets a translucent background
// with a blur and the card shadow. Wider screens have no header: the sidebar is always open.
export function AppHeader({ action }: { action?: ReactNode }) {
  const [scrolled, setScrolled] = useState(false);
  useEffect(() => {
    const onScroll = () => setScrolled(window.scrollY > 0);
    onScroll();
    window.addEventListener("scroll", onScroll, { passive: true });
    return () => window.removeEventListener("scroll", onScroll);
  }, []);
  return (
    <header
      data-print="hide"
      className={cn(
        "sticky top-0 z-10 flex h-16 shrink-0 items-center gap-2 px-4 transition-shadow duration-150 md:hidden",
        scrolled && "bg-background/80 shadow-card backdrop-blur-sm",
      )}
    >
      <SidebarTrigger className="-ms-2" />
      <Link href={routes.home} aria-label="Tenure, home" className="rounded-sm text-foreground">
        <Wordmark signature className="w-20 md:w-20" />
      </Link>
      {action === undefined ? null : <div className="ms-auto">{action}</div>}
    </header>
  );
}
