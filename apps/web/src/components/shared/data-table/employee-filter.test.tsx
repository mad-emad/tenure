// @vitest-environment happy-dom
import { cleanup, render, screen } from "@testing-library/react";
import { NuqsTestingAdapter } from "nuqs/adapters/testing";
import { afterEach, expect, it, vi } from "vitest";
import { EmployeeFilter } from "./employee-filter";
import { useTableState } from "./use-table-state";

afterEach(cleanup);

const pedro = { id: "p52", displayName: "Pedro Alves", pictureUrl: null, secondary: "#52" };

function Harness({ selected }: { selected: typeof pedro | null }) {
  const table = useTableState({ defaultSort: "name", filters: { holderId: {} } });
  return (
    <EmployeeFilter
      label="Holder"
      name="holderId"
      table={table}
      search={{ people: [], onSearch: vi.fn(), loading: false, selected }}
    />
  );
}

it("shows the person the URL holds even when they are not among the options", () => {
  render(
    <NuqsTestingAdapter searchParams="?holderId=p52">
      <Harness selected={pedro} />
    </NuqsTestingAdapter>,
  );

  expect(screen.getByText("Pedro Alves")).toBeTruthy();
});

it("shows nobody when no person is chosen", () => {
  render(
    <NuqsTestingAdapter searchParams="">
      <Harness selected={null} />
    </NuqsTestingAdapter>,
  );

  expect(screen.queryByText("Pedro Alves")).toBeNull();
});
