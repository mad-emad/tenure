import type { Metadata } from "next";
import { SignInForm } from "@/features/identity/components/sign-in-form";
import { redirectSignedIn, redirectWhileSetup } from "@/lib/session/require-session";

export const metadata: Metadata = { title: "Sign in" };

export default async function SignInPage({ searchParams }: PageProps<"/sign-in">) {
  await redirectWhileSetup();
  await redirectSignedIn();
  const { next } = await searchParams;
  return <SignInForm next={typeof next === "string" ? next : null} />;
}
