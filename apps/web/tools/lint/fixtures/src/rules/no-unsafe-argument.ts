// expect: typescript(no-unsafe-argument)
function double(value: number): number {
  return value * 2;
}

export function run(text: string): number {
  return double(JSON.parse(text));
}
