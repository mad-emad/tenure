import type { Metadata, Viewport } from "next";
import localFont from "next/font/local";
import { headers } from "next/headers";
import type { ReactNode } from "react";
import { AppProviders } from "@/components/layout/app-providers";
import { themeColors } from "@/components/layout/theme-colors";
import { nonceHeader } from "@/lib/session/cookie";
import "./globals.css";

// Inter, self-hosted and subset to Latin at weights 400 to 700 (10-interface.md UI-09).
const inter = localFont({
  src: "./fonts/inter-variable.woff2",
  weight: "400 700",
  display: "swap",
  variable: "--font-sans",
  fallback: ["ui-sans-serif", "system-ui", "sans-serif"],
});

const description =
  "Open-source HR for the whole company: leave, attendance, pay, hiring and approvals, on a server you run.";

const hostPattern = /^[a-z0-9.-]+(?::\d{1,5})?$/i;

/** The address the page was asked at, so share cards point at this deployment and no other. */
function requestOrigin(source: Headers): URL | undefined {
  const host = source.get("x-forwarded-host") ?? source.get("host");
  if (!host || !hostPattern.test(host)) {
    return undefined;
  }
  const protocol = source.get("x-forwarded-proto") === "http" ? "http" : "https";
  return new URL(`${protocol}://${host}`);
}

export async function generateMetadata(): Promise<Metadata> {
  return {
    metadataBase: requestOrigin(await headers()),
    title: { default: "Tenure", template: "%s · Tenure" },
    description,
    applicationName: "Tenure",
    appleWebApp: { title: "Tenure", statusBarStyle: "default" },
    formatDetection: { telephone: false, email: false, address: false },
    openGraph: { type: "website", siteName: "Tenure", title: "Tenure", description, locale: "en" },
    twitter: { card: "summary_large_image", title: "Tenure", description },
  };
}

export const viewport: Viewport = {
  themeColor: [
    { media: "(prefers-color-scheme: light)", color: themeColors.light },
    { media: "(prefers-color-scheme: dark)", color: themeColors.dark },
  ],
};

export default async function RootLayout({ children }: { children: ReactNode }) {
  const nonce = (await headers()).get(nonceHeader) ?? undefined;
  return (
    <html lang="en" dir="ltr" className={inter.variable} suppressHydrationWarning>
      <body className="min-h-dvh bg-background font-sans text-foreground antialiased">
        <AppProviders nonce={nonce}>{children}</AppProviders>
      </body>
    </html>
  );
}
