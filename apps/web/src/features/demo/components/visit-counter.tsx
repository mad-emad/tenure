"use client";

import { usePathname } from "next/navigation";
import { useEffect } from "react";
import { countVisit, type VisitCounterSettings } from "@/features/demo/visits";

/** Counts visits to the public demo pages; rendered only when the operator set it up (DEMO-73). */
export function VisitCounter({ collector, websiteId }: VisitCounterSettings) {
  const pathname = usePathname();
  useEffect(() => {
    countVisit(pathname, { collector, websiteId });
  }, [collector, websiteId, pathname]);
  return null;
}
