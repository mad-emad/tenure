import { describe, expect, it } from "vitest";
import { activeQuery, insertMention, segments, toDisplay, toStored } from "./mention-text";

const names = { e1: "Mira Holt", e2: "Ana Lee", e3: "Ana Leeds" };

describe("mention tokens (X-83)", () => {
  it("shows each token as the person's current name", () => {
    expect(toDisplay("Thanks @[e1] and @[e2]!", names)).toEqual({
      text: "Thanks @Mira Holt and @Ana Lee!",
      mentions: [
        { id: "e1", displayName: "Mira Holt" },
        { id: "e2", displayName: "Ana Lee" },
      ],
    });
  });

  it("cuts stored text into runs and mentions, naming an unknown id plainly", () => {
    expect(segments("Hi @[e9]\nbye", names)).toEqual([
      { kind: "text", text: "Hi " },
      { kind: "mention", id: "e9", name: "Former colleague" },
      { kind: "text", text: "\nbye" },
    ]);
  });

  it("writes names back as tokens, longest first so similar names stay apart", () => {
    const mentions = [
      { id: "e2", displayName: "Ana Lee" },
      { id: "e3", displayName: "Ana Leeds" },
    ];
    expect(toStored("@Ana Leeds met @Ana Lee", mentions)).toBe("@[e3] met @[e2]");
  });

  it("leaves an @ that names nobody chosen as text", () => {
    expect(toStored("mail me @home", [])).toBe("mail me @home");
  });
});

describe("activeQuery", () => {
  it("finds the query after an @ at the start or after a space", () => {
    expect(activeQuery("@mi", 3)).toEqual({ start: 0, query: "mi" });
    expect(activeQuery("hello @Mira H", 13)).toEqual({ start: 6, query: "Mira H" });
  });

  it("ignores an @ inside a word, across lines or in a token", () => {
    expect(activeQuery("name@example", 12)).toBeNull();
    expect(activeQuery("@mi\nra", 6)).toBeNull();
    expect(activeQuery("no at here", 10)).toBeNull();
  });
});

describe("insertMention", () => {
  it("replaces the typed query with the name and moves the caret after it", () => {
    expect(insertMention("hi @mi there", 3, 6, "Mira Holt")).toEqual({
      text: "hi @Mira Holt  there",
      caret: 14,
    });
  });
});
