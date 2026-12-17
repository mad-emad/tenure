import { describe, expect, it } from "vitest";
import { likedByWords } from "./likes";

// ANN-13: who liked a post is said in words beside the row, not behind the heart's count.
describe("likedByWords", () => {
  it("writes the whole name of the only person who liked it", () => {
    expect(likedByWords("Amara Okafor", 1)).toBe("Amara Okafor");
  });

  it("writes the first person's given name and how many more", () => {
    expect(likedByWords("Amara Okafor", 2)).toBe("Amara and 1 other");
    expect(likedByWords("Amara Okafor", 9)).toBe("Amara and 8 others");
  });
});
