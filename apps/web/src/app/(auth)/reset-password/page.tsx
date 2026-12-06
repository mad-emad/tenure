import type { Metadata } from "next";
import { ResetPasswordCard } from "@/features/identity/components/reset-password-card";
import { demoBackHref, redirectWhileSetup } from "@/lib/session/require-session";

export const metadata: Metadata = { title: "Choose a new password" };

// Renders for anyone holding a link, signed in or not (WEB-05, WEB-07).
export default async function ResetPasswordPage() {
  await redirectWhileSetup();
  return <ResetPasswordCard demoBackHref={await demoBackHref()} />;
}
