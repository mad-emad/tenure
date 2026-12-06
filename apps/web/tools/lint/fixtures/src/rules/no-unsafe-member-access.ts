// expect: typescript(no-unsafe-member-access)
export function run(text: string): unknown {
  const length: unknown = JSON.parse(text).length;
  return length;
}
