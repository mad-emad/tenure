import type { Metadata } from "next";
import { ActivateCard } from "@/features/identity/components/activate-card";
import { demoBackHref, redirectWhileSetup } from "@/lib/session/require-session";

export const metadata: Metadata = { title: "Activate your account" };

// Renders for anyone holding a link, signed in or not (WEB-05, WEB-07).
export default async function ActivatePage() {
  await redirectWhileSetup();
  return <ActivateCard demoBackHref={await demoBackHref()} />;
}
