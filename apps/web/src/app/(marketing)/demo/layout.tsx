import type { ReactNode } from "react";

// The screens of `/demo` share one frame that keeps its height on a phone (stage.css), so the
// feature cards under it do not move while the page asks for a demo, sets it up and shows it.
export default function DemoLayout({ children }: { children: ReactNode }) {
  return <div className="stage-hold">{children}</div>;
}
