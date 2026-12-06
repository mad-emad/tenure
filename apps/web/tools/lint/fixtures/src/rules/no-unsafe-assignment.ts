// expect: typescript(no-unsafe-assignment)
export function run(text: string): number {
  const value: number = JSON.parse(text);
  return value;
}
