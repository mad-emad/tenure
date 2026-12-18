// @vitest-environment happy-dom
import { cleanup, render, screen, within } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import { NuqsTestingAdapter, type UrlUpdateEvent } from "nuqs/adapters/testing";
import type { ReactNode } from "react";
import { afterEach, describe, expect, it, vi } from "vitest";
import { DataTable } from "./data-table";
import type { DataTableColumn, ListQuery, PagedResponse } from "./types";
import { routes } from "@/lib/routes";
import { useTableState } from "./use-table-state";

type Department = { id: string; name: string; head: string; people: number };

const columns: DataTableColumn<Department>[] = [
  { id: "name", header: "Name", sortKey: "name", cell: (row) => row.name },
  {
    id: "head",
    header: "Head",
    cell: (row) => row.head,
    hideable: true,
    note: (row) => (row.people > 10 ? "A large team" : null),
  },
  { id: "people", header: "People", sortKey: "people", align: "end", cell: (row) => row.people },
];

const departments: Department[] = [
  { id: "d1", name: "Operations", head: "Mira Holt", people: 12 },
  { id: "d2", name: "Finance", head: "Jonas Pike", people: 5 },
];

function listQuery(
  data: PagedResponse<Department> | undefined,
  overrides: Partial<ListQuery<Department>> = {},
) {
  return {
    data,
    isPending: data === undefined,
    isError: false,
    error: null,
    refetch: vi.fn(),
    ...overrides,
  };
}

const page2 = { items: departments, total: 60, page: 2, pageSize: 25 };

function Departments({ query }: { query: ListQuery<Department> }) {
  const table = useTableState({ defaultSort: "name", filters: { status: {} } });
  return (
    <>
      <output aria-label="Request parameters">{JSON.stringify(table.params)}</output>
      <DataTable
        columns={columns}
        query={query}
        table={table}
        searchLabel="Search departments"
        emptyState={{ title: "No departments yet." }}
        rowActions={(row) =>
          row.people > 10
            ? [
                { label: `Edit ${row.name}`, onSelect: () => undefined },
                { label: "Delete", onSelect: () => undefined, destructive: true },
              ]
            : [{ label: "Edit", onSelect: () => undefined }]
        }
        rowHref={(row) => routes.expense(row.id)}
      />
    </>
  );
}

function renderTable(
  query: ListQuery<Department>,
  search = "",
  onUrlUpdate?: (event: UrlUpdateEvent) => void,
): void {
  const wrapper = ({ children }: { children: ReactNode }) => (
    <NuqsTestingAdapter searchParams={search} onUrlUpdate={onUrlUpdate} hasMemory>
      {children}
    </NuqsTestingAdapter>
  );
  render(<Departments query={query} />, { wrapper });
}

function setViewportWidth(width: number): void {
  const api: unknown = Reflect.get(window, "happyDOM");
  if (
    typeof api === "object" &&
    api !== null &&
    "setViewport" in api &&
    typeof api.setViewport === "function"
  ) {
    Reflect.apply(api.setViewport, api, [{ width, height: 800 }]);
  }
}

afterEach(() => {
  cleanup();
  setViewportWidth(1280);
});

describe("DataTable URL state (WEB-28, UI-39)", () => {
  it("reads page, sort and search from the URL and sends them as request parameters", () => {
    renderTable(listQuery(page2), "?page=2&sort=-people&q=ops&status=active");
    const params = screen.getByRole("status", { name: "Request parameters" }).textContent;
    expect(JSON.parse(params)).toEqual({
      page: 2,
      pageSize: 25,
      sort: "-people",
      q: "ops",
      status: "active",
    });
    expect(screen.getByRole("columnheader", { name: /People/ }).getAttribute("aria-sort")).toBe(
      "descending",
    );
    expect(screen.getByText("Showing 26–50 of 60")).toBeTruthy();
  });

  it("writes a sort change to the URL and goes back to page 1", async () => {
    const onUrlUpdate = vi.fn<(event: UrlUpdateEvent) => void>();
    renderTable(listQuery(page2), "?page=2", onUrlUpdate);
    await userEvent.click(screen.getByRole("button", { name: /Name/ }));
    await vi.waitFor(() => expect(onUrlUpdate).toHaveBeenCalled());
    const last = onUrlUpdate.mock.calls.at(-1)?.[0];
    expect(last?.searchParams.get("sort")).toBe("-name");
    expect(last?.searchParams.has("page")).toBe(false);
  });

  it("moves to the next page", async () => {
    const onUrlUpdate = vi.fn<(event: UrlUpdateEvent) => void>();
    renderTable(listQuery(page2), "?page=2", onUrlUpdate);
    await userEvent.click(screen.getByRole("button", { name: "Next page" }));
    await vi.waitFor(() => expect(onUrlUpdate).toHaveBeenCalled());
    expect(onUrlUpdate.mock.calls.at(-1)?.[0].searchParams.get("page")).toBe("3");
  });

  it("offers Clear filters when a search finds nothing, and clears the URL", async () => {
    const onUrlUpdate = vi.fn<(event: UrlUpdateEvent) => void>();
    renderTable(
      listQuery({ items: [], total: 0, page: 1, pageSize: 25 }),
      "?q=zzz&status=archived",
      onUrlUpdate,
    );
    await userEvent.click(screen.getByRole("button", { name: "Clear filters" }));
    await vi.waitFor(() => expect(onUrlUpdate).toHaveBeenCalled());
    expect(onUrlUpdate.mock.calls.at(-1)?.[0].queryString).toBe("");
  });

  it.each(["?page=0", "?page=-2"])("asks for page 1 when the URL says %s", (search) => {
    renderTable(listQuery(page2), search);
    const params = screen.getByRole("status", { name: "Request parameters" }).textContent;
    expect(JSON.parse(params)).toMatchObject({ page: 1 });
  });

  it("says a page past the end is past the end and leads back", async () => {
    const onUrlUpdate = vi.fn<(event: UrlUpdateEvent) => void>();
    renderTable(
      listQuery({ items: [], total: 10, page: 99, pageSize: 25 }),
      "?page=99",
      onUrlUpdate,
    );
    expect(screen.getByText("Showing 0 of 10")).toBeTruthy();
    expect(screen.getByText("This page is past the end of the list.")).toBeTruthy();
    expect(screen.queryByText("No departments yet.")).toBeNull();
    await userEvent.click(screen.getByRole("button", { name: "Previous page" }));
    await vi.waitFor(() => expect(onUrlUpdate).toHaveBeenCalled());
    expect(onUrlUpdate.mock.calls.at(-1)?.[0].searchParams.get("page") ?? "1").toBe("1");
  });

  it("shows the no-data empty state when nothing narrows the list", () => {
    renderTable(listQuery({ items: [], total: 0, page: 1, pageSize: 25 }));
    expect(screen.getByText("No departments yet.")).toBeTruthy();
    expect(screen.queryByRole("button", { name: "Clear filters" })).toBeNull();
  });
});

describe("DataTable states (UI-42)", () => {
  it("shows the skeleton with the real headers while loading", () => {
    renderTable(listQuery(undefined));
    expect(screen.getByText("Loading")).toBeTruthy();
    expect(screen.getByRole("columnheader", { name: "Head" })).toBeTruthy();
  });

  it("shows the inline error with a retry", async () => {
    const query = listQuery(undefined, {
      isPending: false,
      isError: true,
      error: new Error("boom"),
    });
    renderTable(query);
    await userEvent.click(screen.getByRole("button", { name: "Try again" }));
    expect(query.refetch).toHaveBeenCalled();
  });
});

describe("DataTable layouts (UI-40, UI-57)", () => {
  it("shows the count alone under a list that fits the smallest page", () => {
    renderTable(listQuery({ items: departments, total: 4, page: 1, pageSize: 25 }));
    expect(screen.getByText("Showing 1–4 of 4")).toBeTruthy();
    expect(screen.queryByRole("navigation", { name: "Pages" })).toBeNull();
    expect(screen.queryByText("Rows per page")).toBeNull();
  });

  it("offers no column menu for a table of a few columns", () => {
    renderTable(listQuery(page2));
    expect(screen.queryByRole("button", { name: "Columns" })).toBeNull();
  });

  it("renders table markup with a link on the primary cell and a labelled action menu", () => {
    renderTable(listQuery(page2));
    const table = screen.getByRole("table");
    const row = within(table).getByRole("row", { name: /Operations/ });
    expect(within(row).getByRole("link", { name: "Operations" }).getAttribute("href")).toBe(
      "/expenses/d1",
    );
    expect(within(row).getByRole("button", { name: "Actions for Operations" })).toBeTruthy();
  });

  it("shows a lone row action as its own button and a column's remark under its cell", () => {
    renderTable(listQuery(page2));
    const table = screen.getByRole("table");
    const finance = within(table).getByRole("row", { name: /Finance/ });
    expect(within(finance).getByRole("button", { name: "Edit: Finance" })).toBeTruthy();
    expect(within(finance).queryByRole("button", { name: "Actions for Finance" })).toBeNull();
    expect(within(finance).queryByText("A large team")).toBeNull();
    const operations = within(table).getByRole("row", { name: /Operations/ });
    expect(within(operations).getByText("A large team")).toBeTruthy();
  });

  it("renders cards that keep the column labels below md", () => {
    setViewportWidth(360);
    const name = "A".repeat(150);
    renderTable(
      listQuery({ ...page2, items: [{ id: "d1", name, head: "Mira Holt", people: 12 }] }),
    );
    expect(screen.queryByRole("table")).toBeNull();
    const card = screen.getAllByRole("listitem")[0];
    if (card === undefined) {
      throw new Error("no card");
    }
    const link = within(card).getByRole("link", { name });
    expect(link.closest(".wrap-anywhere")).not.toBeNull();
    expect(within(card).getByText("Head")).toBeTruthy();
    expect(within(card).getByText("Mira Holt")).toBeTruthy();
    expect(within(card).getByText("A large team")).toBeTruthy();
    expect(within(card).getByRole("button", { name: `Actions for ${name}` })).toBeTruthy();
  });
});
