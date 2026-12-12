"use client";

import { useRouter } from "next/navigation";
import { useState } from "react";
import { ConfirmDialog } from "@/components/shared/confirm-dialog";
import { useGetDemo } from "@/lib/api/generated/demo/demo";
import type { DemoPersonKey } from "@/lib/api/generated/model";
import { routes } from "@/lib/routes";
import { useSession } from "@/lib/session/session-provider";
import { requestStart } from "../demo-storage";
import { useEnterAs } from "../hooks/use-enter-as";
import { useNow } from "../hooks/use-now";
import { DemoBarView } from "./demo-bar-view";

function LiveDemoBar() {
  const demo = useGetDemo();
  const now = useNow(60_000);
  const router = useRouter();
  const enter = useEnterAs(demo.data?.currentPerson);
  const [announcement, setAnnouncement] = useState("");
  const [confirming, setConfirming] = useState(false);

  if (demo.data === undefined) {
    return <div data-print="hide" className="h-11 border-b bg-info-subtle" />;
  }
  const people = demo.data.people;
  async function switchTo(person: DemoPersonKey) {
    await enter.enter(person);
    const name = people.find((card) => card.person === person)?.name ?? "";
    setAnnouncement(`You are now viewing as ${name}`);
  }
  return (
    <>
      <DemoBarView
        demo={demo.data}
        now={now}
        switching={enter.pending}
        announcement={announcement}
        onSwitch={(person) => void switchTo(person)}
        onStartOver={() => setConfirming(true)}
      />
      <ConfirmDialog
        open={confirming}
        onOpenChange={setConfirming}
        title="Start over?"
        description="This deletes your workspace and everything you changed, and creates a fresh one."
        confirmLabel="Start over"
        destructive
        onConfirm={async () => {
          // `/demo` sends the start-over with a new key and shows the provisioning screen (§4.3).
          requestStart("startOver");
          router.push(routes.demo);
        }}
      />
    </>
  );
}

// The demo bar above the app header in a demo organization (10-interface.md UI-53, 09-demo.md
// §4.3); nothing outside one.
export function DemoBar() {
  const session = useSession();
  if (!session.organization.isDemo) {
    return null;
  }
  return <LiveDemoBar />;
}
