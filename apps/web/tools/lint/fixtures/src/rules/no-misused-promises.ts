// expect: typescript(no-misused-promises)
type Button = { addEventListener(type: string, listener: () => void): void };

export function wire(button: Button, save: () => Promise<void>): void {
  button.addEventListener("click", async () => {
    await save();
  });
}
