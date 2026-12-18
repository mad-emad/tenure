// @vitest-environment happy-dom
import { act, cleanup, render, screen } from "@testing-library/react";
import type { ReactNode } from "react";
import { afterEach, beforeEach, describe, expect, it, vi } from "vitest";
import { OrgChartTree } from "./org-chart-tree";
import type { OrgNode } from "./org-chart-types";

// The tree library draws with d3 and measures nothing here; the test reads the centre it is given
// and has it draw the first person, inside an `svg` as the library does.
vi.mock("react-d3-tree", () => ({
  Tree: ({
    translate,
    data,
    renderCustomNodeElement,
  }: {
    translate: { x: number; y: number };
    data: { children: { name: string }[] };
    renderCustomNodeElement: (props: { nodeDatum: { name: string } }) => ReactNode;
  }) => (
    <div data-testid="tree" data-x={translate.x}>
      <svg>{data.children.map((child) => renderCustomNodeElement({ nodeDatum: child }))}</svg>
    </div>
  ),
}));

const observers: { callback: () => void; element: Element | null; disconnected: boolean }[] = [];

class FakeResizeObserver {
  private readonly entry: (typeof observers)[number];

  constructor(callback: () => void) {
    this.entry = { callback, element: null, disconnected: false };
    observers.push(this.entry);
  }

  observe(element: Element): void {
    this.entry.element = element;
  }

  disconnect(): void {
    this.entry.disconnected = true;
  }
}

const root: OrgNode = {
  id: "p1",
  person: { displayName: "Mira Holt", pictureUrl: null },
  department: "Studio",
  directReports: 0,
  reports: [],
};

function resizeTo(width: number): void {
  const observer = observers.at(-1);
  if (observer === undefined || observer.element === null) {
    throw new Error("Nothing is observed.");
  }
  Object.defineProperty(observer.element, "clientWidth", { configurable: true, value: width });
  act(() => observer.callback());
}

describe("OrgChartTree", () => {
  beforeEach(() => {
    observers.length = 0;
    vi.stubGlobal("ResizeObserver", FakeResizeObserver);
  });

  afterEach(() => {
    cleanup();
    vi.unstubAllGlobals();
  });

  it("centres the tree again when its container resizes", () => {
    render(<OrgChartTree roots={[root]} organizationName="Northwind Studio" />);
    expect(screen.queryByTestId("tree")).toBeNull();

    resizeTo(800);
    expect(screen.getByTestId("tree").dataset.x).toBe("400");

    resizeTo(1200);
    expect(screen.getByTestId("tree").dataset.x).toBe("600");
  });

  it("stops observing once the chart is gone", () => {
    const { unmount } = render(<OrgChartTree roots={[root]} organizationName="Northwind Studio" />);

    unmount();

    expect(observers.length).toBeGreaterThan(0);
    expect(observers.every((observer) => observer.disconnected)).toBe(true);
  });

  // Safari on the iPhone loses HTML inside a `foreignObject` when the tree is panned or zoomed.
  it("draws a person with SVG shapes and text, with no HTML inside the tree", () => {
    const { container } = render(
      <OrgChartTree
        roots={[
          {
            ...root,
            person: { displayName: "Mira Holt", pictureUrl: null, secondary: "Studio Lead" },
          },
        ]}
        organizationName="Northwind Studio"
      />,
    );
    resizeTo(800);

    expect(container.querySelector("foreignObject")).toBeNull();
    const texts = [...container.querySelectorAll("svg text")].map((text) => text.textContent);
    expect(texts).toEqual(["MH", "Mira Holt", "Studio Lead", "Studio"]);
  });
});
