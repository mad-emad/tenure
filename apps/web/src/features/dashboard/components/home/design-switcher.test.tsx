// @vitest-environment happy-dom
import { cleanup, render, screen, waitFor } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import { NuqsTestingAdapter, type UrlUpdateEvent } from "nuqs/adapters/testing";
import { afterEach, expect, it, vi } from "vitest";
import { DesignSwitcher } from "./design-switcher";
import { useHomeDesign } from "./use-home-design";

afterEach(() => {
  cleanup();
  localStorage.clear();
});

function Switcher() {
  const [design, choose] = useHomeDesign();
  return <DesignSwitcher design={design} onChoose={choose} />;
}

const pressed = () =>
  screen
    .getAllByRole("button", { pressed: true })
    .map((button) => button.textContent)
    .join();

it("shows the current home until a design is chosen", () => {
  render(
    <NuqsTestingAdapter>
      <Switcher />
    </NuqsTestingAdapter>,
  );

  expect(pressed()).toBe("Current");
});

it("opens a design from its address and remembers it in this browser", async () => {
  render(
    <NuqsTestingAdapter searchParams="?design=3">
      <Switcher />
    </NuqsTestingAdapter>,
  );

  expect(pressed()).toBe("3Brief");
  await waitFor(() => expect(localStorage.getItem("tenure.home.design")).toBe("3"));
});

it("puts the chosen design in the address, and takes it out for the current home", async () => {
  const onUrlUpdate = vi.fn<(event: UrlUpdateEvent) => void>();
  const user = userEvent.setup();
  render(
    <NuqsTestingAdapter onUrlUpdate={onUrlUpdate} hasMemory>
      <Switcher />
    </NuqsTestingAdapter>,
  );

  await user.click(screen.getByRole("button", { name: /Week/ }));
  await waitFor(() => expect(pressed()).toBe("4Week"));
  expect(onUrlUpdate.mock.lastCall?.[0].queryString).toBe("?design=4");

  await user.click(screen.getByRole("button", { name: "Current" }));
  await waitFor(() => expect(pressed()).toBe("Current"));
  expect(onUrlUpdate.mock.lastCall?.[0].queryString).toBe("");
});

it("falls back to the remembered design when the address names none", () => {
  localStorage.setItem("tenure.home.design", "2");
  render(
    <NuqsTestingAdapter>
      <Switcher />
    </NuqsTestingAdapter>,
  );

  expect(pressed()).toBe("2Mosaic");
});
