"use client";

import { useTheme } from "next-themes";
import { Page } from "@/components/shared/page";
import { PageHeader } from "@/components/shared/page-header";
import { Card, CardContent, CardDescription, CardHeader, CardTitle } from "@/components/ui/card";
import { Label } from "@/components/ui/label";
import { RadioGroup, RadioGroupItem } from "@/components/ui/radio-group";
import { useSession } from "@/lib/session/session-provider";
import { ChangePasswordForm } from "./change-password-form";

// Account settings (01-product.md M03): the theme and the password. In a demo organization the
// password section says it is not available (09-demo.md DEMO-42).
export function AccountSettings() {
  const { organization } = useSession();
  const { resolvedTheme, setTheme } = useTheme();
  return (
    <Page>
      <PageHeader title="Account settings" />
      <Card>
        <CardHeader>
          <CardTitle>Theme</CardTitle>
          <CardDescription>Applies on this device.</CardDescription>
        </CardHeader>
        <CardContent>
          <RadioGroup
            aria-label="Theme"
            value={resolvedTheme === "dark" ? "dark" : "light"}
            onValueChange={setTheme}
            className="flex flex-wrap gap-6"
          >
            {(["light", "dark"] as const).map((theme) => (
              <div key={theme} className="flex items-center gap-2">
                <RadioGroupItem id={`theme-${theme}`} value={theme} />
                <Label htmlFor={`theme-${theme}`}>{theme === "light" ? "Light" : "Dark"}</Label>
              </div>
            ))}
          </RadioGroup>
        </CardContent>
      </Card>
      <Card>
        <CardHeader>
          <CardTitle>Password</CardTitle>
          {organization.isDemo ? (
            <CardDescription>Not available in the demo.</CardDescription>
          ) : null}
        </CardHeader>
        {organization.isDemo ? null : (
          <CardContent>
            <ChangePasswordForm />
          </CardContent>
        )}
      </Card>
    </Page>
  );
}
