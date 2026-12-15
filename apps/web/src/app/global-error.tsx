"use client";

import { RestartIcon } from "@solar-icons/react/linear/restart";
import { Button } from "@/components/ui/button";
import "./globals.css";

// The last resort for an error in the root layout (05-architecture.md WEB-38). It replaces the
// root layout, so it renders its own document; no stack trace, no exception message.
export default function GlobalError({
  reset,
}: {
  error: Error & { digest?: string };
  reset: () => void;
}) {
  return (
    <html lang="en" dir="ltr">
      <body className="min-h-dvh bg-background font-sans text-foreground antialiased">
        <title>Something went wrong · Tenure</title>
        <main className="flex min-h-dvh flex-col items-center justify-center gap-4 px-4 text-center">
          <span className="text-2xl font-semibold tracking-tight">Tenure</span>
          <h1 className="text-2xl font-semibold">Something went wrong</h1>
          <p className="text-sm text-muted-foreground">
            The page could not be shown. Try again in a moment.
          </p>
          <Button variant="outline" onClick={reset}>
            <RestartIcon aria-hidden />
            Try again
          </Button>
        </main>
      </body>
    </html>
  );
}
