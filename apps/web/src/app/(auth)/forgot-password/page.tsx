import type { Metadata } from "next";
import { ForgotPasswordForm } from "@/features/identity/components/forgot-password-form";
import { redirectSignedIn, redirectWhileSetup } from "@/lib/session/require-session";

export const metadata: Metadata = { title: "Forgot password" };

export default async function ForgotPasswordPage() {
  await redirectWhileSetup();
  await redirectSignedIn();
  return <ForgotPasswordForm />;
}
