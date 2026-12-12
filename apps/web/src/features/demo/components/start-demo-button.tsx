"use client";

import { useRouter } from "next/navigation";
import { Button, type ButtonProps } from "@/components/ui/button";
import { routes } from "@/lib/routes";
import { requestStart } from "../demo-storage";

// "Try demo" and "Start a new demo" (09-demo.md §2.1 step 1, DEMO-27): the click leaves the
// one-time flag and opens `/demo`, which starts provisioning; following a link alone never does
// (DEMO-01).
export function StartDemoButton({
  children,
  size = "lg",
}: {
  children: string;
  size?: ButtonProps["size"];
}) {
  const router = useRouter();
  return (
    <Button
      size={size}
      onClick={() => {
        requestStart("start");
        router.push(routes.demo);
      }}
    >
      {children}
    </Button>
  );
}
