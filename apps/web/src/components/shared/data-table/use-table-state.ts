"use client";

import {
  debounce,
  parseAsInteger,
  parseAsNativeArrayOf,
  parseAsNumberLiteral,
  parseAsString,
  useQueryStates,
} from "nuqs";
import { useMemo } from "react";
import {
  clampPage,
  defaultPageSize,
  type FilterValue,
  isActiveFilter,
  nextSort,
  type PageSize,
  pageSizes,
  toParams,
} from "./table-codecs";

export type FilterDefinition = { multiple?: boolean; defaultValue?: string | string[] };

export type TableStateOptions = {
  /** The list's default sort key (API-58), left out of the URL. */
  defaultSort: string;
  defaultPageSize?: PageSize;
  /** Filter names are the API's (`status`, `departmentId`); `multiple` repeats the parameter. */
  filters?: Record<string, FilterDefinition>;
};

// Every filter is read as a list, so one parser type covers single and repeated parameters; a
// single filter is a list of at most one value, which writes the same `status=active` URL.
const stringList = parseAsNativeArrayOf(parseAsString);

function asList(value: string | string[] | undefined): string[] {
  if (value === undefined) {
    return [];
  }
  return Array.isArray(value) ? value : [value];
}

function filterParsers(filters: Record<string, FilterDefinition>) {
  const parsers: Record<string, typeof stringList> = {};
  for (const [name, definition] of Object.entries(filters)) {
    parsers[name] = stringList.withDefault(asList(definition.defaultValue));
  }
  return parsers;
}

function toFilterValue(list: string[], definition: FilterDefinition | undefined): FilterValue {
  if (definition?.multiple === true) {
    return list;
  }
  return list[0] ?? null;
}

const push = { history: "push" } as const;

function useFilters(definitions: Record<string, FilterDefinition>) {
  const key = JSON.stringify(definitions);
  // oxlint-disable-next-line react-hooks/exhaustive-deps, react/memo-dependencies -- compared by value
  const parsers = useMemo(() => filterParsers(definitions), [key]);
  const [lists, setLists] = useQueryStates(parsers);
  const filters: Record<string, FilterValue> = {};
  for (const name of Object.keys(definitions)) {
    filters[name] = toFilterValue(lists[name] ?? [], definitions[name]);
  }
  const activeFilterCount = Object.entries(filters).filter(([name, value]) =>
    isActiveFilter(value, definitions[name]?.defaultValue ?? null),
  ).length;
  return { filters, activeFilterCount, setLists };
}

const coreParsers = (size: PageSize) => ({
  page: parseAsInteger.withDefault(1),
  pageSize: parseAsNumberLiteral(pageSizes).withDefault(size),
  q: parseAsString.withDefault(""),
});

// The one owner of a table's page, page size, sort, search and filters (05-architecture.md
// WEB-28, WEB-29): in the query string, defaults left out, search debounced 300 ms with
// `replace`, and every change of search, sort or a filter back on page 1.
export function useTableState(options: TableStateOptions) {
  const sortParser = useMemo(
    () => parseAsString.withDefault(options.defaultSort),
    [options.defaultSort],
  );
  const [core, setCore] = useQueryStates(coreParsers(options.defaultPageSize ?? defaultPageSize));
  const { pageSize, q } = core;
  const page = clampPage(core.page);
  const [sort, setSort] = useQueryStates({ sort: sortParser });
  const { filters, activeFilterCount, setLists } = useFilters(options.filters ?? {});
  const names = Object.keys(filters);

  return {
    page,
    pageSize,
    sort: sort.sort,
    q,
    filters,
    activeFilterCount,
    /** True when a search or a filter narrows the list: an empty result is "no results". */
    narrowed: q.trim() !== "" || activeFilterCount > 0,
    params: toParams({ page, pageSize, sort: sort.sort, q, filters }),
    setPage: (next: number) => void setCore({ page: next }, push),
    setPageSize: (next: PageSize) => void setCore({ pageSize: next, page: null }, push),
    toggleSort: (sortKey: string) => {
      void setSort({ sort: nextSort(sort.sort, sortKey) }, push);
      void setCore({ page: null }, push);
    },
    setSearch: (text: string) =>
      void setCore({ q: text, page: null }, { history: "replace", limitUrlUpdates: debounce(300) }),
    setFilter: (name: string, value: FilterValue) => {
      void setLists({ [name]: value === null ? null : asList(value) }, push);
      void setCore({ page: null }, push);
    },
    clearFilters: () => {
      void setLists(Object.fromEntries(names.map((name) => [name, null])), push);
      void setCore({ q: null, page: null }, push);
    },
  };
}

export type TableState = ReturnType<typeof useTableState>;
