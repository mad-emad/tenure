"use client";

import { Home2Icon } from "@solar-icons/react/linear/home-2";
import Link from "next/link";
import { ErrorState } from "@/components/shared/error-state";
import { Page } from "@/components/shared/page";
import { Button } from "@/components/ui/button";
import { homeFor } from "@/lib/routes";
import { useSession } from "@/lib/session/session-provider";

// The application's error boundary (05-architecture.md WEB-38, 10-interface.md UI-44): a short
// message, the trace id of an ApiError, "Try again" and a link home. No stack trace.
export default function SignedInError({
  error,
  reset,
}: {
  error: Error & { digest?: string };
  reset: () => void;
}) {
  const session = useSession();
  return (
    <Page>
      <ErrorState variant="page" error={error} onRetry={reset}>
        <Button asChild variant="ghost">
          <Link href={homeFor(session)}>
            <Home2Icon aria-hidden />
            Go home
          </Link>
        </Button>
      </ErrorState>
    </Page>
  );
}
