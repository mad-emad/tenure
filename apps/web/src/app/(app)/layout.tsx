import { cookies } from "next/headers";
import type { ReactNode } from "react";
import { AppShell } from "@/components/layout/app-shell";
import { sidebarCookie } from "@/components/ui/sidebar-cookie";
import { DemoBar, DemoHeaderSwitch } from "@/features/demo/components/demo-bar";
import { NotificationBell } from "@/features/notifications/components/notification-bell";
import { PeopleCommandResults } from "@/features/people/components/command-search";
import { requireSession } from "@/lib/session/require-session";

// The signed-in group (05-architecture.md WEB-02, WEB-21, WEB-33): reads the session, redirects
// without one, renders the shell and fills its module slots.
export default async function SignedInLayout({ children }: { children: ReactNode }) {
  const session = await requireSession();
  const sidebarCollapsed = (await cookies()).get(sidebarCookie)?.value === "collapsed";
  return (
    <AppShell
      session={session}
      sidebarCollapsed={sidebarCollapsed}
      slots={{
        notificationBell: <NotificationBell />,
        peopleSearch: <PeopleCommandResults />,
        demoBar: <DemoBar />,
        headerAction: <DemoHeaderSwitch />,
      }}
    >
      {children}
    </AppShell>
  );
}
