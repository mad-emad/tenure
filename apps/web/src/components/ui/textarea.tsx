import type { ComponentProps } from "react";
import { cn } from "@/lib/utils";
import { typedClasses } from "./input";

export function Textarea({ className, ...props }: ComponentProps<"textarea">) {
  return (
    <textarea
      data-slot="textarea"
      className={cn(typedClasses, "field-sizing-content min-h-20 py-2", className)}
      {...props}
    />
  );
}
