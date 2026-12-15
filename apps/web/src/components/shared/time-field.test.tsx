// @vitest-environment happy-dom
import { cleanup, fireEvent, render, screen } from "@testing-library/react";
import { useState } from "react";
import { afterEach, describe, expect, it, vi } from "vitest";
import { TimeControl } from "./time-field";

afterEach(cleanup);

// A form field's stand-in: it holds what the time field sends, as react-hook-form would.
function Harness({
  initial,
  onChange,
}: {
  initial: string | null;
  onChange: (v: string | null) => void;
}) {
  const [value, setValue] = useState(initial);
  return (
    <TimeControl
      label="Check-in time"
      value={value}
      onChange={(next) => {
        setValue(next);
        onChange(next);
      }}
    />
  );
}

const hour = () => screen.getByRole("spinbutton", { name: "Check-in time, hour" });
const minute = () => screen.getByRole("spinbutton", { name: "Check-in time, minute" });

// 10-interface.md UI-75: hour, minute and AM or PM, holding `HH:mm` on a 24-hour clock.
describe("TimeControl", () => {
  it("shows a 24-hour value as a 12-hour time", () => {
    render(<Harness initial="17:05" onChange={vi.fn()} />);
    expect(hour()).toHaveProperty("value", "05");
    expect(minute()).toHaveProperty("value", "05");
    expect(screen.getByRole("combobox", { name: "Check-in time, AM or PM" }).textContent).toContain(
      "PM",
    );
  });

  it("moves on to the minute once the hour is whole and sends the time once both are", () => {
    const onChange = vi.fn();
    render(<Harness initial={null} onChange={onChange} />);
    hour().focus();
    fireEvent.change(hour(), { target: { value: "9" } });
    expect(hour()).toHaveProperty("value", "09");
    expect(document.activeElement).toBe(minute());
    fireEvent.change(minute(), { target: { value: "30" } });
    expect(onChange).toHaveBeenLastCalledWith("09:30");
  });

  it("steps a part with the arrow keys, wrapping like a clock", () => {
    const onChange = vi.fn();
    render(<Harness initial="12:59" onChange={onChange} />);
    fireEvent.keyDown(minute(), { key: "ArrowUp" });
    expect(onChange).toHaveBeenLastCalledWith("12:00");
    fireEvent.keyDown(hour(), { key: "ArrowUp" });
    expect(onChange).toHaveBeenLastCalledWith("13:00");
  });

  it("takes a whole time pasted into the hour", () => {
    const onChange = vi.fn();
    render(<Harness initial={null} onChange={onChange} />);
    fireEvent.change(hour(), { target: { value: "5:45 pm" } });
    expect(onChange).toHaveBeenLastCalledWith("17:45");
  });

  it("sends null while the time is unfinished", () => {
    const onChange = vi.fn();
    render(<Harness initial="09:30" onChange={onChange} />);
    fireEvent.change(minute(), { target: { value: "" } });
    expect(onChange).toHaveBeenLastCalledWith(null);
    expect(hour()).toHaveProperty("value", "09");
  });
});
