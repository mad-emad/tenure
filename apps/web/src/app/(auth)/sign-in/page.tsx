import type { Metadata } from "next";
import { DemoReturnGate } from "@/features/demo/components/demo-return";
import { SignInForm } from "@/features/identity/components/sign-in-form";
import { redirectSignedIn, redirectWhileSetup } from "@/lib/session/require-session";

export const metadata: Metadata = { title: "Sign in" };

export default async function SignInPage({ searchParams }: PageProps<"/sign-in">) {
  await redirectWhileSetup();
  await redirectSignedIn();
  const { next, demo } = await searchParams;
  return (
    <DemoReturnGate returning={demo === "1"}>
      <SignInForm next={typeof next === "string" ? next : null} />
    </DemoReturnGate>
  );
}
