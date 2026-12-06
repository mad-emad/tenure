"use client";

import { cva, type VariantProps } from "class-variance-authority";
import type { ComponentProps } from "react";
import { cn } from "@/lib/utils";
import { buttonVariants } from "./button";
import { Tooltip, TooltipContent, TooltipTrigger } from "./tooltip";

// Icon-only control; `label` is required and is both the accessible name and the tooltip
// (10-interface.md A11Y-03). Small sizes reach 40 px on touch screens (A11Y-16).
const iconSizes = cva("px-0", {
  variants: {
    size: {
      default: "size-10",
      sm: "size-9 pointer-coarse:after:absolute pointer-coarse:after:-inset-0.5",
      xs: "size-8 pointer-coarse:after:absolute pointer-coarse:after:-inset-1",
    },
  },
  defaultVariants: { size: "default" },
});

export type IconButtonProps = Omit<ComponentProps<"button">, "aria-label"> &
  VariantProps<typeof iconSizes> &
  Pick<VariantProps<typeof buttonVariants>, "variant"> & {
    label: string;
    /** Leaves the tooltip out where the label is already written next to the button. */
    tooltip?: boolean;
  };

export function IconButton({
  label,
  size,
  variant = "ghost",
  tooltip = true,
  className,
  type = "button",
  ...props
}: IconButtonProps) {
  const button = (
    <button
      type={type}
      aria-label={label}
      data-slot="icon-button"
      className={cn(buttonVariants({ variant }), iconSizes({ size }), className)}
      {...props}
    />
  );
  if (!tooltip) {
    return button;
  }
  return (
    <Tooltip>
      <TooltipTrigger asChild>{button}</TooltipTrigger>
      <TooltipContent>{label}</TooltipContent>
    </Tooltip>
  );
}
