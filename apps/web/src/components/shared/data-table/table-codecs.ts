// Pure helpers of the table's URL state (05-architecture.md WEB-28, API-58), tested on their own.

export const pageSizes = [10, 25, 50] as const;
export type PageSize = (typeof pageSizes)[number];
export const defaultPageSize: PageSize = 25;

export type SortState = { key: string; descending: boolean };

/** `-startDate` is `startDate`, descending (API-58). */
export function parseSort(sort: string): SortState {
  return sort.startsWith("-")
    ? { key: sort.slice(1), descending: true }
    : { key: sort, descending: false };
}

export function formatSort({ key, descending }: SortState): string {
  return descending ? `-${key}` : key;
}

/** Clicking a column: a new column sorts ascending, the sorted one flips. */
export function nextSort(current: string, key: string): string {
  const state = parseSort(current);
  return state.key === key ? formatSort({ key, descending: !state.descending }) : key;
}

export type FilterValue = string | string[] | null;

/** Whether a filter holds something other than its default. */
export function isActiveFilter(value: FilterValue, defaultValue: FilterValue = null): boolean {
  if (value === null || (Array.isArray(value) && value.length === 0)) {
    return false;
  }
  return JSON.stringify(value) !== JSON.stringify(defaultValue);
}

/** The request parameters, as the generated hook takes them: empty values left out (WEB-28). */
export function toParams(state: {
  page: number;
  pageSize: number;
  sort: string;
  q: string;
  filters: Record<string, FilterValue>;
}): Record<string, string | number | string[]> {
  const params: Record<string, string | number | string[]> = {
    page: state.page,
    pageSize: state.pageSize,
    sort: state.sort,
  };
  const q = state.q.trim();
  if (q !== "") {
    params["q"] = q;
  }
  for (const [name, value] of Object.entries(state.filters)) {
    if (value !== null && !(Array.isArray(value) && value.length === 0)) {
      params[name] = value;
    }
  }
  return params;
}

/** The page of a `page` parameter: 1-based, so anything below 1 is page 1 (X-20). */
export function clampPage(page: number): number {
  return Math.max(1, page);
}

/** "Showing 26–50 of 153" (UI-40); a page past the end shows none of them. */
export function rangeText(page: number, pageSize: number, total: number): string {
  const offset = (page - 1) * pageSize;
  if (offset >= total) {
    return `Showing 0 of ${String(total)}`;
  }
  const first = offset + 1;
  const last = Math.min(page * pageSize, total);
  return `Showing ${String(first)}–${String(last)} of ${String(total)}`;
}

/** The page numbers to show: the first, the last, the current one and its neighbours. */
export function pageNumbers(page: number, pageCount: number): (number | "gap")[] {
  const wanted = new Set(
    [1, pageCount, page - 1, page, page + 1].filter((n) => n >= 1 && n <= pageCount),
  );
  const sorted = [...wanted].toSorted((a, b) => a - b);
  return sorted.flatMap((n, index) => {
    const previous = sorted[index - 1];
    return previous !== undefined && n - previous > 1 ? ["gap" as const, n] : [n];
  });
}
