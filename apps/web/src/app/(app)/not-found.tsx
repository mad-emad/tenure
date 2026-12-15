import { Home2Icon } from "@solar-icons/react/linear/home-2";
import Link from "next/link";
import { Wordmark } from "@/components/shared/wordmark";
import { Button } from "@/components/ui/button";
import { homeFor, routes } from "@/lib/routes";
import { getSession } from "@/lib/session/get-session";

// "Page not found" inside the shell (WEB-39): what the area guards and the canonical record
// pages show, revealing nothing (PROD-10).
export default async function SignedInNotFound() {
  const session = await getSession();
  return (
    <div className="flex flex-col items-center justify-center gap-4 px-4 py-24 text-center">
      <Wordmark className="text-2xl" />
      <h1 className="text-2xl font-semibold">Page not found</h1>
      <p className="text-sm text-muted-foreground">The page you are looking for does not exist.</p>
      <Button asChild variant="outline">
        <Link href={session === null ? routes.signIn : homeFor(session)}>
          <Home2Icon aria-hidden />
          Go home
        </Link>
      </Button>
    </div>
  );
}
