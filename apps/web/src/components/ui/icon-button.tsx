"use client";

import type { VariantProps } from "class-variance-authority";
import type { ComponentProps } from "react";
import { cn } from "@/lib/utils";
import { buttonVariants } from "./button";
import { Tooltip, TooltipContent, TooltipTrigger } from "./tooltip";

// Icon-only control; `label` is required and is both the accessible name and the tooltip
// (10-interface.md A11Y-03). It is the same 40 px square everywhere, with the button's 44 px tap
// area (A11Y-16).
export type IconButtonProps = Omit<ComponentProps<"button">, "aria-label"> &
  Pick<VariantProps<typeof buttonVariants>, "variant"> & {
    label: string;
    /** Leaves the tooltip out where the label is already written next to the button. */
    tooltip?: boolean;
    /** Where the tooltip opens; above the button unless it would cover what it points at. */
    tooltipSide?: ComponentProps<typeof TooltipContent>["side"];
  };

export function IconButton({
  label,
  variant = "ghost",
  tooltip = true,
  tooltipSide,
  className,
  type = "button",
  ...props
}: IconButtonProps) {
  const button = (
    <button
      type={type}
      aria-label={label}
      data-slot="icon-button"
      className={cn(buttonVariants({ variant }), "size-10 px-0", className)}
      {...props}
    />
  );
  if (!tooltip) {
    return button;
  }
  return (
    <Tooltip>
      <TooltipTrigger asChild>{button}</TooltipTrigger>
      <TooltipContent side={tooltipSide}>{label}</TooltipContent>
    </Tooltip>
  );
}
