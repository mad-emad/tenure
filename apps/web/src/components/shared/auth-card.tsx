import type { ReactNode } from "react";

// Shared content column. Long names and instructions must wrap without widening the layout.
export function AuthCard({
  title,
  description,
  children,
}: {
  title: string;
  description?: ReactNode;
  children: ReactNode;
}) {
  return (
    <div className="daybreak-form flex min-w-0 flex-col gap-6 wrap-anywhere">
      <div className="flex flex-col gap-2">
        <h1 className="text-3xl leading-tight font-semibold tracking-tight md:text-4xl">{title}</h1>
        {description === undefined ? null : (
          <div className="text-sm text-muted-foreground">{description}</div>
        )}
      </div>
      {children}
    </div>
  );
}
