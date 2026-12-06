// @vitest-environment happy-dom
import { cleanup, render, screen } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import { useState } from "react";
import { afterEach, describe, expect, it, vi } from "vitest";
import { MentionInput } from "./mention-input";

const people = [
  { id: "e1", displayName: "Mira Holt", pictureUrl: null },
  { id: "e2", displayName: "Milo Grant", pictureUrl: null },
];

function Box({ onSearch, initial = "" }: { onSearch: (query: string) => void; initial?: string }) {
  const [value, setValue] = useState(initial);
  return (
    <>
      <MentionInput
        aria-label="Comment"
        value={value}
        onChange={setValue}
        names={{ e1: "Mira Holt" }}
        people={people}
        onSearch={onSearch}
      />
      <output aria-label="Stored">{value}</output>
    </>
  );
}

afterEach(cleanup);

describe("MentionInput (X-83)", () => {
  it("searches the typed name and stores the picked person as a token", async () => {
    const onSearch = vi.fn<(query: string) => void>();
    render(<Box onSearch={onSearch} />);
    await userEvent.type(screen.getByRole("textbox", { name: "Comment" }), "Hi @mi");
    expect(onSearch).toHaveBeenLastCalledWith("mi");
    await userEvent.click(await screen.findByRole("option", { name: /Milo Grant/ }));
    expect(screen.getByRole("textbox", { name: "Comment" })).toHaveProperty(
      "value",
      "Hi @Milo Grant ",
    );
    expect(screen.getByRole("status", { name: "Stored" }).textContent).toBe("Hi @[e2] ");
  });

  it("shows stored tokens as names and keeps Enter as a new line when the list is closed", async () => {
    render(<Box onSearch={() => undefined} initial="Thanks @[e1]" />);
    const box = screen.getByRole("textbox", { name: "Comment" });
    expect(box).toHaveProperty("value", "Thanks @Mira Holt");
    await userEvent.type(box, "{Enter}ok");
    expect(screen.getByRole("status", { name: "Stored" }).textContent).toBe("Thanks @[e1]\nok");
  });

  it("drops a mention whose name was edited away", async () => {
    render(<Box onSearch={() => undefined} initial="@[e1]" />);
    const box = screen.getByRole("textbox", { name: "Comment" });
    await userEvent.type(box, "{Backspace}");
    expect(screen.getByRole("status", { name: "Stored" }).textContent).toBe("@Mira Hol");
  });
});
