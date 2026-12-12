"use client";

import { useSearchParams } from "next/navigation";
import { parseAsString, useQueryStates } from "nuqs";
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
 * The chosen in-page tab, kept in the query string so it survives reload (section 5). Switching
 * clears the rest of the query string, the tables' state, except the keys in `keep`: tabs nested
 * inside another tab keep their parent's param (`keep: ["tab"]`), so the sub-view stays linkable
 * and the parent tab stays open.
 * @public
 */
export function useTabParam(
  param: string,
  defaultValue: string,
  options: { keep?: readonly string[] } = {},
): [string, (value: string) => void] {
  const search = useSearchParams();
  // A tab owns its query string. Reset core keys even when a debounced search is still queued.
  const keys = new Set(["sort", "page", "pageSize", "q", ...search.keys()]);
  keys.delete(param);
  for (const key of options.keep ?? []) {
    keys.delete(key);
  }
  const parsers = Object.fromEntries([...keys].map((key) => [key, parseAsString]));
  const [state, setState] = useQueryStates(
    { ...parsers, [param]: parseAsString.withDefault(defaultValue) },
    { history: "push" },
  );
  const value = state[param] ?? defaultValue;

  return [
    value,
    (next: string) => {
      if (next !== value) {
        const reset = Object.fromEntries([...keys].map((key) => [key, null]));
        void setState({ ...reset, [param]: next === defaultValue ? null : next });
      }
    },
  ];
}
