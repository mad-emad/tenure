import type { ReactNode } from "react";
import { TitleFrame } from "./title-frame";
import { Wordmark } from "./wordmark";

// The one card of the auth screens (UI-32): grey and borderless, the wordmark, the framed `h1`,
// then the form.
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
    <div className="flex w-full max-w-sm flex-col gap-6 rounded-lg border border-transparent bg-auth-card p-6 shadow-card">
      <div className="flex flex-col items-center gap-4 text-center">
        <Wordmark className="text-2xl" />
        <TitleFrame size="auth" className="mb-0">
          {title}
        </TitleFrame>
        {description === undefined ? null : (
          <div className="text-sm text-muted-foreground">{description}</div>
        )}
      </div>
      {children}
    </div>
  );
}
