// expect: typescript(no-unnecessary-type-assertion)
export function run(value: string): string {
  return value as string;
}
