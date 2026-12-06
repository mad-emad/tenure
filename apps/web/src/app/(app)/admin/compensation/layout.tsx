import type { ReactNode } from "react";
import { requireArea } from "@/lib/session/require-session";

// The Compensation area's guard (05-architecture.md WEB-02): "page not found" for anyone outside it.
// Navigation only; the API checks every request again.
export default async function CompensationAreaLayout({ children }: { children: ReactNode }) {
  await requireArea("compensation");
  return children;
}
