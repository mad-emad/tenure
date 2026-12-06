import type { ReactNode } from "react";
import { cn } from "@/lib/utils";

// The frame of every signed-in page (UI-37): gutter, bottom padding and the `max-w-6xl` cap,
// or no cap for the `wide` variant.
export function Page({
  children,
  variant = "default",
}: {
  children: ReactNode;
  variant?: "default" | "wide";
}) {
  return (
    <div
      data-print="uncap"
      className={cn(
        "mx-auto flex w-full min-w-0 flex-col gap-6 px-4 pb-4 md:px-6 md:pb-6",
        variant === "default" && "max-w-6xl",
      )}
    >
      {children}
    </div>
  );
}
