// expect: typescript(no-unsafe-return)
export function run(text: string): number {
  return JSON.parse(text);
}
