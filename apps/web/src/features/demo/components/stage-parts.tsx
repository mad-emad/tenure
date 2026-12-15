import type { ReactNode } from "react";

// One demo screen in the sign-in form's column, in the same order on each: a heading, one short
// line, what the screen holds, the action and a closing note.
export function StageText({
  title,
  titleId,
  lead,
  children,
  action,
  note,
}: {
  title: string;
  titleId?: string;
  lead?: string;
  children?: ReactNode;
  action?: ReactNode;
  note?: string;
}) {
  return (
    <div className="daybreak-form flex min-w-0 flex-col motion-safe:animate-in motion-safe:duration-500 motion-safe:ease-out motion-safe:fade-in-0">
      <div className="flex flex-col gap-3">
        <h1 id={titleId} className="text-balance">
          {title}
        </h1>
        {lead === undefined ? null : (
          <p className="text-base text-pretty text-muted-foreground">{lead}</p>
        )}
      </div>
      {children}
      {action === undefined && note === undefined ? null : (
        <div className="flex flex-col gap-3">
          {action}
          {note === undefined ? null : (
            <p className="text-center text-sm text-pretty text-muted-foreground">{note}</p>
          )}
        </div>
      )}
    </div>
  );
}
