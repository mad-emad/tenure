"use client";

import { parseAsString, useQueryState } from "nuqs";
import type { ReactNode } from "react";
import { Badge } from "@/components/ui/badge";
import { TabsList, TabsTrigger, Tabs as TabsRoot } from "@/components/ui/tabs";

export type TabItem = { value: string; label: string; count?: number };

/**
 * Tabs inside one page (10-interface.md section 5). Controlled: a list's status tabs pass the
 * table state's filter (`?status=approved`, WEB-30); other in-page tabs use `useTabParam`.
 */
export function Tabs({
  label,
  tabs,
  value,
  onValueChange,
  children,
}: {
  /** The accessible name of the tab list. */
  label: string;
  tabs: TabItem[];
  value: string;
  onValueChange: (value: string) => void;
  /** The `TabsContent` panels, when the tabs switch content rather than a filter. */
  children?: ReactNode;
}) {
  return (
    <TabsRoot value={value} onValueChange={onValueChange} className="flex min-w-0 flex-col gap-4">
      <TabsList aria-label={label} className="w-fit">
        {tabs.map((tab) => (
          <TabsTrigger key={tab.value} value={tab.value}>
            {tab.label}
            {tab.count === undefined ? null : <Badge variant="secondary">{tab.count}</Badge>}
          </TabsTrigger>
        ))}
      </TabsList>
      {children}
    </TabsRoot>
  );
}

/**
 * The chosen in-page tab, kept in the query string so it survives reload (section 5).
 * @public
 */
export function useTabParam(
  param: string,
  defaultValue: string,
): [string, (value: string) => void] {
  const [value, setValue] = useQueryState(
    param,
    parseAsString.withDefault(defaultValue).withOptions({ history: "push" }),
  );
  return [value, (next: string) => void setValue(next === defaultValue ? null : next)];
}
