import type { ComponentProps } from "react";
import { cn } from "@/lib/utils";
import { focusRing } from "./focus";

// 40 px, grey outline, the shared focus ring (10-interface.md section 5).
export const controlClasses = cn(
  "w-full min-w-0 rounded-md border border-input bg-background px-3 text-sm placeholder:text-muted-foreground",
  "transition-colors duration-150 ease-out disabled:cursor-not-allowed disabled:opacity-50",
  "aria-invalid:border-danger-foreground",
  focusRing,
);

export function Input({ className, type = "text", ...props }: ComponentProps<"input">) {
  return (
    <input
      type={type}
      data-slot="input"
      className={cn(controlClasses, "h-10", className)}
      {...props}
    />
  );
}
