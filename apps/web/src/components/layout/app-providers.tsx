"use client";

import { QueryClientProvider } from "@tanstack/react-query";
import { ThemeProvider, useTheme } from "next-themes";
import { NuqsAdapter } from "nuqs/adapters/next/app";
import { type ReactNode, useEffect, useState } from "react";
import { Toaster } from "@/components/shared/notify";
import { TooltipProvider } from "@/components/ui/tooltip";
import { useIsMobile } from "@/components/ui/use-is-mobile";
import { createQueryClient } from "@/lib/api/query-client";
import { themeColors } from "./theme-colors";

// The theme-color meta tags start from the device's preference; once the person picks a theme
// they follow the active one (UI-21).
function ThemeColor() {
  const { resolvedTheme } = useTheme();
  useEffect(() => {
    const color = resolvedTheme === "dark" ? themeColors.dark : themeColors.light;
    for (const meta of document.querySelectorAll<HTMLMetaElement>('meta[name="theme-color"]')) {
      meta.content = color;
    }
  }, [resolvedTheme]);
  return null;
}

function ResponsiveToaster() {
  return <Toaster position={useIsMobile() ? "bottom-center" : "top-center"} />;
}

// The root providers (05-architecture.md §6.1): the query client, URL state, the theme (class on
// `<html>`, applied before first paint, following the device until the person chooses; UI-22),
// tooltips and the toast host.
export function AppProviders({
  nonce,
  children,
}: {
  nonce: string | undefined;
  children: ReactNode;
}) {
  const [queryClient] = useState(createQueryClient);
  return (
    <ThemeProvider
      attribute="class"
      defaultTheme="system"
      enableSystem
      disableTransitionOnChange
      nonce={nonce}
    >
      <QueryClientProvider client={queryClient}>
        <NuqsAdapter>
          <TooltipProvider>
            {children}
            <ResponsiveToaster />
            <ThemeColor />
          </TooltipProvider>
        </NuqsAdapter>
      </QueryClientProvider>
    </ThemeProvider>
  );
}
