import { describe, expect, it } from "vitest";
import { fromParts, readTime, settledPart, stepPart, toParts, typedPart } from "./time-values";

describe("toParts and fromParts", () => {
  it("reads a 24-hour time as a 12-hour one and back", () => {
    expect(toParts("09:05")).toEqual({ hour: "09", minute: "05", period: "AM" });
    expect(toParts("13:30")).toEqual({ hour: "01", minute: "30", period: "PM" });
    expect(fromParts({ hour: "01", minute: "30", period: "PM" })).toBe("13:30");
    expect(fromParts({ hour: "9", minute: "5", period: "AM" })).toBe("09:05");
  });

  it("puts midnight and noon at 12", () => {
    expect(toParts("00:15")).toEqual({ hour: "12", minute: "15", period: "AM" });
    expect(toParts("12:00")).toEqual({ hour: "12", minute: "00", period: "PM" });
    expect(fromParts({ hour: "12", minute: "15", period: "AM" })).toBe("00:15");
    expect(fromParts({ hour: "12", minute: "00", period: "PM" })).toBe("12:00");
  });

  it("gives empty parts for no time and no time for unfinished parts", () => {
    expect(toParts(null)).toEqual({ hour: "", minute: "", period: "AM" });
    expect(toParts("25:00")).toEqual({ hour: "", minute: "", period: "AM" });
    expect(fromParts({ hour: "", minute: "30", period: "AM" })).toBeNull();
    expect(fromParts({ hour: "0", minute: "30", period: "AM" })).toBeNull();
    expect(fromParts({ hour: "10", minute: "60", period: "AM" })).toBeNull();
  });
});

describe("stepPart", () => {
  it("steps and wraps like a clock", () => {
    expect(stepPart("11", 1, 1, 12)).toBe("12");
    expect(stepPart("12", 1, 1, 12)).toBe("01");
    expect(stepPart("01", -1, 1, 12)).toBe("12");
    expect(stepPart("59", 1, 0, 59)).toBe("00");
    expect(stepPart("00", -1, 0, 59)).toBe("59");
  });

  it("starts an empty part at its first or last value", () => {
    expect(stepPart("", 1, 1, 12)).toBe("01");
    expect(stepPart("", -1, 0, 59)).toBe("59");
  });
});

describe("typedPart", () => {
  it("waits for a second digit only when one could follow", () => {
    expect(typedPart("1", 12)).toEqual({ text: "1", complete: false });
    expect(typedPart("7", 12)).toEqual({ text: "7", complete: true });
    expect(typedPart("5", 59)).toEqual({ text: "5", complete: false });
    expect(typedPart("6", 59)).toEqual({ text: "6", complete: true });
  });

  it("keeps the last two digits and drops a first digit that would pass the end", () => {
    expect(typedPart("11", 12)).toEqual({ text: "11", complete: true });
    expect(typedPart("013", 12)).toEqual({ text: "3", complete: true });
    expect(typedPart("1a2", 12)).toEqual({ text: "12", complete: true });
  });
});

describe("settledPart", () => {
  it("pads a whole part and empties one out of range", () => {
    expect(settledPart("7", 1, 12)).toBe("07");
    expect(settledPart("0", 1, 12)).toBe("");
    expect(settledPart("0", 0, 59)).toBe("00");
    expect(settledPart("", 0, 59)).toBe("");
  });
});

describe("readTime", () => {
  it("reads a whole time entered at once", () => {
    expect(readTime("930")).toEqual({ hour: "09", minute: "30", period: "AM" });
    expect(readTime("0545")).toEqual({ hour: "05", minute: "45", period: "AM" });
    expect(readTime("9:30 pm")).toEqual({ hour: "09", minute: "30", period: "PM" });
    expect(readTime("17:45")).toEqual({ hour: "05", minute: "45", period: "PM" });
    expect(readTime("00:10")).toEqual({ hour: "12", minute: "10", period: "AM" });
  });

  it("is null for anything that is not a time", () => {
    expect(readTime("12")).toBeNull();
    expect(readTime("2560")).toBeNull();
    expect(readTime("17:45 am")).toBeNull();
  });
});
