import { ArrowLeftIcon } from "@solar-icons/react/linear/arrow-left";
import Link from "next/link";
import type { Route } from "next";
import { Button } from "@/components/ui/button";

// What a reset or invitation link shows in a demo organization (04-security.md SEC-41, D62).
export function DemoPasswordNotice({ backHref }: { backHref: Route }) {
  return (
    <div className="flex flex-col gap-4 text-center">
      <p className="text-sm text-muted-foreground">
        Passwords are not set in the demo. Demo people sign in from the demo page, without a
        password.
      </p>
      <Button asChild>
        <Link href={backHref}>
          <ArrowLeftIcon aria-hidden className="rtl:rotate-180" />
          Back to the demo
        </Link>
      </Button>
    </div>
  );
}
