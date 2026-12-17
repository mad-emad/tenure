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
import { DemoBarPlaceholder, DemoBarView, DemoSwitch } from "./demo-bar-view";

// What the band and the phone header's switcher share: the demo, switching people (announced to
// a screen reader) and Start over behind its confirmation.
function useDemoControls() {
  const demo = useGetDemo();
  const router = useRouter();
  const enter = useEnterAs(demo.data?.currentPerson);
  const [announcement, setAnnouncement] = useState("");
  const [confirming, setConfirming] = useState(false);
  const people = demo.data?.people ?? [];
  const confirm = (
    <ConfirmDialog
      open={confirming}
      onOpenChange={setConfirming}
      title="Start over?"
      description="This deletes your workspace and everything you changed, and creates a fresh one."
      confirmLabel="Restart demo"
      destructive
      onConfirm={async () => {
        // `/demo` sends the start-over with a new key and shows the provisioning screen (§4.3).
        requestStart("startOver");
        router.push(routes.demo);
      }}
    />
  );
  return {
    data: demo.data,
    switching: enter.pending,
    announcement,
    confirm,
    onSwitch: (person: DemoPersonKey) => {
      void enter.enter(person).then(() => {
        const name = people.find((card) => card.person === person)?.name ?? "";
        setAnnouncement(`You are now viewing as ${name}`);
      });
    },
    onStartOver: () => setConfirming(true),
  };
}

function LiveDemoBar() {
  const controls = useDemoControls();
  const now = useNow(60_000);
  if (controls.data === undefined) {
    return <DemoBarPlaceholder />;
  }
  return (
    <>
      <DemoBarView
        demo={controls.data}
        now={now}
        switching={controls.switching}
        announcement={controls.announcement}
        onSwitch={controls.onSwitch}
        onStartOver={controls.onStartOver}
      />
      {controls.confirm}
    </>
  );
}

function LiveHeaderSwitch() {
  const controls = useDemoControls();
  if (controls.data === undefined) {
    return null;
  }
  return (
    <>
      <DemoSwitch
        compact
        demo={controls.data}
        switching={controls.switching}
        onSwitch={controls.onSwitch}
        onStartOver={controls.onStartOver}
      />
      <p className="sr-only" aria-live="polite">
        {controls.announcement}
      </p>
      {controls.confirm}
    </>
  );
}

/** The switcher in the phone's app header (UI-53), where the band has no room for it. */
export function DemoHeaderSwitch() {
  const session = useSession();
  return session.organization.isDemo ? <LiveHeaderSwitch /> : null;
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
