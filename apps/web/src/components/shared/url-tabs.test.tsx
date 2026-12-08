// @vitest-environment happy-dom
import { cleanup, render, screen, waitFor } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import { NuqsTestingAdapter, type UrlUpdateEvent } from "nuqs/adapters/testing";
import { afterEach, expect, it, vi } from "vitest";
import { useTableState } from "./data-table/use-table-state";
import { useTabParam } from "./url-tabs";

vi.mock("next/navigation", () => ({
  useSearchParams: () => new URLSearchParams(window.location.search),
}));

afterEach(() => {
  cleanup();
  window.history.replaceState(null, "", "/");
});

function TableQuery({ tab }: { tab: string }) {
  const table = useTableState({
    defaultSort: tab === "leave" ? "-firstDay" : "-submittedAt",
    filters: tab === "leave" ? { leavePolicyId: {} } : { categoryId: {} },
  });
  return (
    <>
      <button type="button" onClick={() => table.setSearch("queued")}>
        Type search
      </button>
      <output aria-label="Request parameters">{JSON.stringify(table.params)}</output>
    </>
  );
}

function ProfileTabs() {
  const [tab, setTab] = useTabParam("tab", "leave");
  return (
    <>
      <button type="button" onClick={() => setTab("leave")}>
        Leave
      </button>
      <button type="button" onClick={() => setTab("expenses")}>
        Expenses
      </button>
      <TableQuery key={tab} tab={tab} />
    </>
  );
}

it.each([
  ["leave", "expenses", "Expenses", "firstDay", "leavePolicyId", "-submittedAt"],
  ["expenses", "leave", "Leave", "total", "categoryId", "-firstDay"],
])(
  "clears %s table state before opening %s",
  async (from, to, label, sort, filter, expectedSort) => {
    const search = `?tab=${from}&sort=${sort}&page=4&pageSize=50&q=old&${filter}=example`;
    window.history.replaceState(null, "", search);
    const onUrlUpdate = vi.fn<(event: UrlUpdateEvent) => void>();
    render(
      <NuqsTestingAdapter searchParams={search} onUrlUpdate={onUrlUpdate} hasMemory>
        <ProfileTabs />
      </NuqsTestingAdapter>,
    );
    const user = userEvent.setup();
    await user.click(screen.getByRole("button", { name: "Type search" }));
    await user.click(screen.getByRole("button", { name: label }));
    const params = screen.getByRole("status", { name: "Request parameters" });
    expect(JSON.parse(params.textContent)).toEqual({ page: 1, pageSize: 25, sort: expectedSort });
    await waitFor(() => {
      const event = onUrlUpdate.mock.lastCall?.[0];
      expect(event?.queryString).toBe(to === "leave" ? "" : "?tab=expenses");
      expect(event?.options.history).toBe("push");
    });
  },
);
