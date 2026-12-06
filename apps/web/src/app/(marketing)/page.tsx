import type { Metadata } from "next";
import Link from "next/link";
import { redirect } from "next/navigation";
import { ThemeToggle } from "@/components/shared/theme-toggle";
import { Wordmark } from "@/components/shared/wordmark";
import { Button } from "@/components/ui/button";
import { homeFor, routes } from "@/lib/routes";
import { getInstance } from "@/lib/session/get-instance";
import { getSession } from "@/lib/session/get-session";

export const metadata: Metadata = { title: { absolute: "Tenure · Open-source HR" } };

// `/` (05-architecture.md WEB-10): the landing page while the demo is enabled, otherwise a
// redirect to setup, home or sign-in. The landing content is WP-21's; this is its first version.
export default async function LandingPage() {
  const [instance, session] = await Promise.all([getInstance(), getSession()]);
  if (!instance.demoEnabled) {
    if (instance.setupRequired) {
      redirect(routes.setup);
    }
    redirect(session === null ? routes.signIn : homeFor(session));
  }
  return (
    <main className="relative flex min-h-dvh flex-col items-center justify-center gap-6 px-4 text-center">
      <div className="absolute end-4 top-4">
        <ThemeToggle variant="compact" />
      </div>
      <Wordmark className="text-3xl" />
      <h1 className="max-w-xl text-2xl font-semibold text-balance">
        An open-source HR system for one organization.
      </h1>
      <div className="flex flex-wrap justify-center gap-2">
        <Button asChild size="lg">
          <Link href={routes.demo}>Try demo</Link>
        </Button>
        {session === null ? null : (
          <Button asChild size="lg" variant="outline">
            <Link href={homeFor(session)}>Continue</Link>
          </Button>
        )}
      </div>
    </main>
  );
}
