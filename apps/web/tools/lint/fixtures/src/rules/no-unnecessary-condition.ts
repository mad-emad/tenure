// expect: typescript(no-unnecessary-condition)
export function run(value: string): string {
  if (value) {
    return value;
  }
  return value ?? "empty";
}
