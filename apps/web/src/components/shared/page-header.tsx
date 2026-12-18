import type { ReactNode } from "react";
import { TitleFrame } from "./title-frame";

export type PageHeaderProps = {
  title: string;
  /** Words under the title; a placeholder while the words load. */
  description?: ReactNode;
  /** The page's actions, at most one of them a `default` (primary) button (UI-38). */
  actions?: ReactNode;
  /** `RouteTabs` under the title row. */
  tabs?: ReactNode;
};

/**
 * A page with several header actions keeps them on one line on a phone: the secondary ones take
 * these classes and show their icon alone, and the primary one takes `primaryActionClasses` and
 * fills the rest of the line.
 */
export const quietActionClasses = "max-sm:w-10 max-sm:shrink-0 max-sm:px-0";
export const primaryActionClasses = "max-sm:flex-1";

/** The words of a secondary header action: read out everywhere, drawn from `sm` up. */
export function ActionLabel({ children }: { children: ReactNode }) {
  return <span className="max-sm:sr-only">{children}</span>;
}

// The top of every signed-in page: one `h1` in the title frame, an optional description, the
// actions at the end edge (wrapping under the title on phones, UI-59, where a lone action takes the
// full width like the other single buttons of a phone screen) and optional tabs.
export function PageHeader({ title, description, actions, tabs }: PageHeaderProps) {
  return (
    <header className="flex flex-col gap-4">
      <div className="flex flex-wrap items-end justify-between gap-4">
        <div className="flex min-w-0 flex-col">
          <TitleFrame>{title}</TitleFrame>
          {description === undefined ? null : (
            <p className="text-sm text-balance text-muted-foreground">{description}</p>
          )}
        </div>
        {actions === undefined ? null : (
          <div
            data-print="hide"
            className="flex flex-wrap items-center gap-2 max-sm:w-full max-sm:*:only:w-full"
          >
            {actions}
          </div>
        )}
      </div>
      {tabs}
    </header>
  );
}
