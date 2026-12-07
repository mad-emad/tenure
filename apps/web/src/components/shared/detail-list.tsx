import type { ReactNode } from "react";

export type DetailRow = { label: string; value: ReactNode };

/**
 * Labelled values of one record (10-interface.md, R-14): a label above its value on a phone, and
 * beside it from the small breakpoint. Each value wraps rather than widening the page.
 */
export function DetailList({ rows }: { rows: DetailRow[] }) {
  return (
    <dl className="grid grid-cols-1 gap-x-6 gap-y-3 text-sm sm:grid-cols-[minmax(10rem,auto)_1fr]">
      {rows.map((row) => (
        <div key={row.label} className="contents">
          <dt className="text-muted-foreground">{row.label}</dt>
          <dd className="min-w-0 break-words">{row.value}</dd>
        </div>
      ))}
    </dl>
  );
}
