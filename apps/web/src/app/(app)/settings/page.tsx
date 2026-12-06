import type { Metadata } from "next";
import { AccountSettings } from "@/features/identity/components/account-settings";

export const metadata: Metadata = { title: "Account settings" };

export default function SettingsPage() {
  return <AccountSettings />;
}
