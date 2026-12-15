import { Home2Icon } from "@solar-icons/react/linear/home-2";
import type { Metadata } from "next";
import Link from "next/link";
import { Wordmark } from "@/components/shared/wordmark";
import { Button } from "@/components/ui/button";
import { routes } from "@/lib/routes";

export const metadata: Metadata = { title: "Page not found" };

// Unknown public URLs, outside the application shell (05-architecture.md WEB-39).
export default function RootNotFound() {
  return (
    <main className="flex min-h-dvh flex-col items-center justify-center gap-4 px-4 text-center">
      <Wordmark className="text-2xl" />
      <h1 className="text-2xl font-semibold">Page not found</h1>
      <p className="text-sm text-muted-foreground">The page you are looking for does not exist.</p>
      <Button asChild variant="outline">
        <Link href={routes.landing}>
          <Home2Icon aria-hidden />
          Go to the start page
        </Link>
      </Button>
    </main>
  );
}
