"use client";

import { useTheme } from "next-themes";
import { useState, useSyncExternalStore } from "react";
import { IconButton } from "@/components/ui/icon-button";
import { SidebarMenuButton } from "@/components/ui/sidebar";
import { Skeleton } from "@/components/ui/skeleton";
import { ThemeGlyph } from "./theme-glyph";

const noop = () => () => undefined;

// True once rendering on the client, where the stored theme is known (UI-33).
function useHydrated(): boolean {
  return useSyncExternalStore(
    noop,
    () => true,
    () => false,
  );
}

export function ThemeToggle({ variant }: { variant: "sidebar" | "compact" | "auth" }) {
  const { resolvedTheme, setTheme } = useTheme();
  const hydrated = useHydrated();
  // Only an explicit switch has an outgoing theme (the auth scene and the glyph's morph read it).
  // Never flash the other theme while hydrating a saved preference.
  const [previous, setPrevious] = useState<"light" | "dark">();
  if (!hydrated) {
    return variant !== "sidebar" ? (
      <Skeleton className="size-10" />
    ) : (
      <Skeleton className="h-10 w-full" />
    );
  }
  const dark = resolvedTheme === "dark";
  const label = dark ? "Switch to light mode" : "Switch to dark mode";
  // Remembering the outgoing theme turns the glyph's morph on; a saved preference never morphs.
  const toggle = () => {
    setPrevious(dark ? "dark" : "light");
    setTheme(dark ? "light" : "dark");
  };
  const animate = previous !== undefined;
  if (variant === "auth") {
    return (
      <IconButton
        label={label}
        aria-pressed={dark}
        className="daybreak-switch"
        data-previous-theme={previous}
        onClick={toggle}
      >
        <ThemeGlyph dark={dark} animate={animate} />
      </IconButton>
    );
  }
  if (variant === "compact") {
    return (
      <IconButton label={label} aria-pressed={dark} onClick={toggle}>
        <ThemeGlyph dark={dark} animate={animate} className="size-5" />
      </IconButton>
    );
  }
  return (
    <SidebarMenuButton aria-label={label} aria-pressed={dark} tooltip={label} onClick={toggle}>
      <ThemeGlyph dark={dark} animate={animate} className="size-5 shrink-0" />
      <span>{dark ? "Dark mode" : "Light mode"}</span>
    </SidebarMenuButton>
  );
}
