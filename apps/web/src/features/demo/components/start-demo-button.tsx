"use client";

import { PlayIcon } from "@solar-icons/react/linear/play";
import { useRouter } from "next/navigation";
import { Button } from "@/components/ui/button";
import { routes } from "@/lib/routes";
import { requestStart } from "../demo-storage";

// "Try demo" and "Start a new demo" (09-demo.md §2.1 step 1, DEMO-27): the click leaves the
// one-time flag and opens `/demo`, which starts provisioning; following a link alone never does
// (DEMO-01).
export function StartDemoButton({ children }: { children: string }) {
  const router = useRouter();
  return (
    <Button
      className="stage-action"
      onClick={() => {
        requestStart("start");
        router.push(routes.demo);
      }}
    >
      <PlayIcon aria-hidden />
      {children}
    </Button>
  );
}
