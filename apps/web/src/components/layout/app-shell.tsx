"use client";

import type { ReactNode } from "react";
import { SidebarInset, SidebarProvider } from "@/components/ui/sidebar";
import { SessionProvider } from "@/lib/session/session-provider";
import type { Session } from "@/lib/session/session";
import { AppHeader } from "./app-header";
import { AppSidebar } from "./app-sidebar";

export type AppShellProps = {
  session: Session;
  /** The sidebar starts as a rail when the person collapsed it last time (UI-51). */
  sidebarCollapsed?: boolean;
  /** The shell slots that show module data (05-architecture.md WEB-33). */
  slots: {
    notificationBell: ReactNode;
    peopleSearch: ReactNode;
    demoBar: ReactNode;
    /** The phone header's end: the demo's "View as" switcher in a demo organization. */
    headerAction?: ReactNode;
  };
  children: ReactNode;
};

// The application shell (10-interface.md section 6.9): sidebar, demo bar, app header, `main`.
export function AppShell({ session, sidebarCollapsed, slots, children }: AppShellProps) {
  return (
    <SessionProvider session={session}>
      <SidebarProvider defaultCollapsed={sidebarCollapsed}>
        <a
          href="#main"
          className="sr-only rounded-md bg-background px-4 py-2 text-sm font-medium focus:not-sr-only focus:fixed focus:start-4 focus:top-4 focus:z-50 focus:ring-2 focus:ring-ring"
        >
          Skip to content
        </a>
        <AppSidebar notificationBell={slots.notificationBell} peopleSearch={slots.peopleSearch} />
        <SidebarInset>
          {slots.demoBar}
          <AppHeader action={slots.headerAction} />
          <main id="main" className="flex min-w-0 flex-1 flex-col">
            {children}
          </main>
        </SidebarInset>
      </SidebarProvider>
    </SessionProvider>
  );
}
