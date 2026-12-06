"use client";

import { useState } from "react";
import { AuthCard } from "@/components/shared/auth-card";
import { SetupCodeStep } from "./setup-code-step";
import { SetupOrganizationStep } from "./setup-organization-step";

// First-run setup in two steps on one page (08-self-hosting.md §6.2); the accepted code is kept
// in memory only, for the final call.
export function SetupCard() {
  const [code, setCode] = useState<string | null>(null);
  return (
    <AuthCard
      title="Set up Tenure"
      description={
        code === null ? "Step 1 of 2: the setup code." : "Step 2 of 2: your organization and you."
      }
    >
      {code === null ? (
        <SetupCodeStep onAccepted={setCode} />
      ) : (
        <SetupOrganizationStep code={code} />
      )}
    </AuthCard>
  );
}
