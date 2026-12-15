import { describe, expect, it } from "vitest";
import {
  addressLimitText,
  countsLine,
  deletionLine,
  durationText,
  firstName,
  timeLeft,
  clockText,
} from "./demo-text";

const now = new Date("2027-03-10T12:42:00Z");

describe("timeLeft", () => {
  it("reads hours and minutes", () => {
    expect(timeLeft("2027-03-10T16:22:00Z", now)).toEqual({ text: "3 h 40 min", soon: false });
  });

  it("warns under 15 minutes", () => {
    expect(timeLeft("2027-03-10T12:54:00Z", now)).toEqual({ text: "12 min", soon: true });
  });

  it("never goes below zero", () => {
    expect(timeLeft("2027-03-10T12:00:00Z", now)).toEqual({ text: "0 min", soon: true });
  });
});

describe("clockText", () => {
  it("reads hours, minutes and seconds", () => {
    expect(clockText("2027-03-10T16:22:09Z", now)).toBe("03:40:09");
  });

  it("never goes below zero", () => {
    expect(clockText("2027-03-10T12:00:00Z", now)).toBe("00:00:00");
  });
});

describe("durationText", () => {
  it.each([
    [240, "4 h"],
    [61, "1 h 1 min"],
    [59, "59 min"],
  ])("%i minutes read %s", (minutes, text) => {
    expect(durationText(minutes)).toBe(text);
  });
});

describe("deletionLine", () => {
  it("gives the local time and the hours left", () => {
    expect(deletionLine("2027-03-10T16:42:00Z", now, "UTC")).toBe(
      "It will be deleted at 16:42 (in 4 hours).",
    );
  });

  it("gives minutes when the hours are not whole", () => {
    expect(deletionLine("2027-03-10T13:12:00Z", now, "UTC")).toBe(
      "It will be deleted at 13:12 (in 30 min).",
    );
  });
});

describe("countsLine", () => {
  it("joins the four counts", () => {
    expect(
      countsLine({ people: 56, departments: 6, waitingForDecision: 14, attendanceDays: 2214 }),
    ).toBe(
      "56 people · 6 departments · 14 requests waiting for a decision · 2,214 days of attendance",
    );
  });
});

describe("words", () => {
  it("takes the first name", () => {
    expect(firstName("Mateo Fernández")).toBe("Mateo");
  });

  it("adds the wait to the address limit's text", () => {
    expect(addressLimitText("You can start another in 23 minutes.")).toBe(
      "Several demos were started from your network recently. You can start another in 23 minutes.",
    );
  });
});
