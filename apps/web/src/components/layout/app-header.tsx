"use client";

import { useEffect, useState } from "react";
import { SidebarTrigger } from "@/components/ui/sidebar";
import { cn } from "@/lib/utils";
import { Breadcrumbs } from "./breadcrumbs";

// The sticky 64 px app header (10-interface.md UI-53): sidebar trigger and breadcrumbs; once the
// page has scrolled, a translucent background with a blur and the card shadow.
export function AppHeader() {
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
        "sticky top-0 z-10 flex h-16 shrink-0 items-center gap-2 px-4 transition-shadow duration-150 md:rounded-t-lg md:px-6",
        scrolled && "bg-background/80 shadow-card backdrop-blur-sm",
      )}
    >
      <SidebarTrigger className="-ms-2" />
      <Breadcrumbs />
    </header>
  );
}
