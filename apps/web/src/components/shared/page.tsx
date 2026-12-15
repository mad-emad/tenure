import type { ReactNode } from "react";

/**
 * The one frame of every signed-in page (UI-37): the same width cap, gutter and top and bottom
 * space everywhere, so pages never jump between full width and centred. Its classes are shared
 * with `PageSkeleton`, so a page and its loading state line up.
 */
export const pageFrame =
  "mx-auto flex w-full max-w-7xl min-w-0 flex-col gap-6 px-4 pt-2 pb-8 sm:px-6 md:pt-8 lg:px-8 lg:pb-12";

export function Page({ busy, children }: { busy?: boolean; children: ReactNode }) {
  return (
    <div data-print="uncap" aria-busy={busy} className={pageFrame}>
      {children}
    </div>
  );
}
