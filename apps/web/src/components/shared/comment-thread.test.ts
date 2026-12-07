import { describe, expect, it } from "vitest";
import { replyParentOf, threadOf } from "./comment-thread";

const c = (id: string, parentId: string | null, createdAt: string) => ({ id, parentId, createdAt });

describe("threadOf (ANN-11, ANN-14)", () => {
  it("lists top-level comments and their replies oldest first", () => {
    const thread = threadOf([
      c("b", null, "2026-12-02T10:00:00Z"),
      c("a", null, "2026-12-01T10:00:00Z"),
      c("a2", "a", "2026-12-03T10:00:00Z"),
      c("a1", "a", "2026-12-02T09:00:00Z"),
    ]);
    expect(
      thread.map((group) => [group.comment.id, group.replies.map((reply) => reply.id)]),
    ).toEqual([
      ["a", ["a1", "a2"]],
      ["b", []],
    ]);
  });

  it("PPL-73 lists top-level comments newest first when asked, replies still oldest first", () => {
    const thread = threadOf(
      [
        c("a", null, "2026-12-01T10:00:00Z"),
        c("b", null, "2026-12-02T10:00:00Z"),
        c("a2", "a", "2026-12-03T10:00:00Z"),
        c("a1", "a", "2026-12-02T09:00:00Z"),
      ],
      "newestFirst",
    );
    expect(
      thread.map((group) => [group.comment.id, group.replies.map((reply) => reply.id)]),
    ).toEqual([
      ["b", []],
      ["a", ["a1", "a2"]],
    ]);
  });

  it("shows a reply whose parent is on another page on its own", () => {
    expect(
      threadOf([c("r", "gone", "2026-12-01T10:00:00Z")]).map((group) => group.comment.id),
    ).toEqual(["r"]);
  });
});

describe("replyParentOf", () => {
  it("answers the top-level comment, also from a reply", () => {
    expect(replyParentOf(c("a", null, ""))).toBe("a");
    expect(replyParentOf(c("a1", "a", ""))).toBe("a");
  });
});
