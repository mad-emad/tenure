"use client";

import { useSession } from "@/lib/session/session-provider";

// The demo bar above the app header in a demo organization (10-interface.md UI-53,
// 09-demo.md). Stub from WP-02: WP-21 builds its content from `GET /api/v1/demo` and keeps this
// name and props.
export function DemoBar() {
  const session = useSession();
  if (!session.organization.isDemo) {
    return null;
  }
  return (
    <div
      data-print="hide"
      className="border-b bg-info-subtle px-4 py-2 text-center text-sm text-info-foreground"
    >
      You are exploring a demo organization.
    </div>
  );
}
