import type { ReactNode } from "react";
import { TitleFrame } from "./title-frame";

export type PageHeaderProps = {
  title: string;
  description?: string;
  /** The page's actions, at most one of them a `default` (primary) button (UI-38). */
  actions?: ReactNode;
  /** `RouteTabs` under the title row. */
  tabs?: ReactNode;
};

// The top of every signed-in page: one `h1` in the title frame, an optional description, the
// actions at the end edge (wrapping under the title on phones, UI-59) and optional tabs.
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
          <div data-print="hide" className="flex flex-wrap items-center gap-2">
            {actions}
          </div>
        )}
      </div>
      {tabs}
    </header>
  );
}
