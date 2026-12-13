"use client";

import { MoonIcon, SunIcon } from "lucide-react";
import { useTheme } from "next-themes";
import { useState, useSyncExternalStore } from "react";
import { IconButton } from "@/components/ui/icon-button";
import { SidebarMenuButton } from "@/components/ui/sidebar";
import { Skeleton } from "@/components/ui/skeleton";
import { cn } from "@/lib/utils";

const noop = () => () => undefined;

// True once rendering on the client, where the stored theme is known (UI-33).
function useHydrated(): boolean {
  return useSyncExternalStore(
    noop,
    () => true,
    () => false,
  );
}

// The sun-and-moon dot: a warm gradient in light, a cool crescent in dark (UI-33). The palette
// is reset to tokens, so the gradients use the nearest tag colours (WP-02 report, gap G-09).
function ThemeDot({ dark, surface }: { dark: boolean; surface: string }) {
  return (
    <span
      aria-hidden
      className={cn(
        "relative size-4 shrink-0 overflow-hidden rounded-full bg-linear-to-br motion-safe:transition-colors motion-safe:duration-500",
        dark ? "from-tag-violet to-tag-cyan" : "from-tag-pink to-tag-amber",
      )}
    >
      <span
        className={cn(
          "absolute -end-1 -top-1 size-3 rounded-full motion-safe:transition-transform motion-safe:duration-500",
          surface,
          dark ? "scale-100" : "scale-0",
        )}
      />
    </span>
  );
}

export function ThemeToggle({ variant }: { variant: "sidebar" | "compact" | "auth" }) {
  const { resolvedTheme, setTheme } = useTheme();
  const hydrated = useHydrated();
  // Only an explicit auth switch has an outgoing scene. Never flash the other
  // theme while hydrating a saved preference.
  const [previous, setPrevious] = useState<"light" | "dark">();
  if (!hydrated) {
    return variant !== "sidebar" ? (
      <Skeleton className="size-10" />
    ) : (
      <Skeleton className="h-8 w-full" />
    );
  }
  const dark = resolvedTheme === "dark";
  const label = dark ? "Switch to light mode" : "Switch to dark mode";
  const toggle = () => setTheme(dark ? "light" : "dark");
  if (variant === "auth") {
    return (
      <IconButton
        label={label}
        aria-pressed={dark}
        className="daybreak-switch"
        data-previous-theme={previous}
        onClick={() => {
          setPrevious(dark ? "dark" : "light");
          toggle();
        }}
      >
        {dark ? <MoonIcon aria-hidden /> : <SunIcon aria-hidden />}
      </IconButton>
    );
  }
  if (variant === "compact") {
    return (
      <IconButton label={label} aria-pressed={dark} onClick={toggle}>
        <ThemeDot dark={dark} surface="bg-background" />
      </IconButton>
    );
  }
  return (
    <SidebarMenuButton
      tooltip={dark ? "Dark mode" : "Light mode"}
      aria-label={label}
      aria-pressed={dark}
      onClick={toggle}
    >
      <ThemeDot dark={dark} surface="bg-sidebar" />
      <span>{dark ? "Dark mode" : "Light mode"}</span>
    </SidebarMenuButton>
  );
}
