"use client";

import { Tabs as TabsPrimitive } from "radix-ui";
import type { ComponentProps } from "react";
import { cn } from "@/lib/utils";
import { focusRing } from "./focus";

// Tab strip of 10-interface.md: `rounded-lg bg-muted p-1`, triggers `rounded-md`, the active one
// `bg-background shadow-card`. A strip that does not fit scrolls inside itself (UI-62), without a
// scrollbar under it: the cut-off tab already says there is more.
export const tabListClasses =
  "inline-flex max-w-full items-center gap-1 overflow-x-auto rounded-lg bg-muted p-1 text-muted-foreground [scrollbar-width:none]";

export const tabTriggerClasses = cn(
  "inline-flex h-8 shrink-0 items-center justify-center gap-2 rounded-md px-3 text-sm font-medium whitespace-nowrap transition-colors duration-150 ease-out hover:text-foreground disabled:pointer-events-none disabled:opacity-50",
  "aria-[current=page]:bg-background aria-[current=page]:text-foreground aria-[current=page]:shadow-card data-[state=active]:bg-background data-[state=active]:text-foreground data-[state=active]:shadow-card",
  focusRing,
);

export const Tabs = TabsPrimitive.Root;

export function TabsList({ className, ...props }: ComponentProps<typeof TabsPrimitive.List>) {
  return <TabsPrimitive.List className={cn(tabListClasses, className)} {...props} />;
}

export function TabsTrigger({ className, ...props }: ComponentProps<typeof TabsPrimitive.Trigger>) {
  return <TabsPrimitive.Trigger className={cn(tabTriggerClasses, className)} {...props} />;
}

/** @public */
export function TabsContent({ className, ...props }: ComponentProps<typeof TabsPrimitive.Content>) {
  return <TabsPrimitive.Content className={cn("outline-none", className)} {...props} />;
}
