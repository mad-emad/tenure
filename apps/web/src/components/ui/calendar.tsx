"use client";

import { ChevronLeftIcon, ChevronRightIcon } from "lucide-react";
import type { ComponentProps } from "react";
import { DayPicker, getDefaultClassNames } from "react-day-picker";
import { cn } from "@/lib/utils";
import { buttonVariants } from "./button";

// The one file that imports the date picker (06-tooling.md TOOL-14). Weeks start on Monday;
// the grid is navigable with the arrow keys and announces the focused date (A11Y-19).
function Chevron({ orientation }: { orientation?: "up" | "down" | "left" | "right" }) {
  return orientation === "left" ? (
    <ChevronLeftIcon aria-hidden className="size-4 rtl:rotate-180" />
  ) : (
    <ChevronRightIcon aria-hidden className="size-4 rtl:rotate-180" />
  );
}

export function Calendar({ className, classNames, ...props }: ComponentProps<typeof DayPicker>) {
  const defaults = getDefaultClassNames();
  const navButton = cn(buttonVariants({ variant: "ghost" }), "size-8 p-0");
  return (
    <DayPicker
      weekStartsOn={1}
      showOutsideDays
      className={cn("p-3", className)}
      classNames={{
        root: cn("w-fit", defaults.root),
        months: "relative flex flex-col gap-4 md:flex-row",
        month: "flex w-full flex-col gap-4",
        nav: "absolute inset-x-0 top-0 flex w-full items-center justify-between",
        button_previous: navButton,
        button_next: navButton,
        month_caption: "flex h-8 w-full items-center justify-center px-8 text-sm font-medium",
        month_grid: "w-full border-collapse",
        weekdays: "flex",
        weekday: "w-9 text-xs font-normal text-muted-foreground",
        week: "mt-1 flex w-full",
        day: "relative size-9 p-0 text-center text-sm",
        day_button: cn(
          buttonVariants({ variant: "ghost" }),
          "size-9 p-0 font-normal aria-selected:opacity-100",
        ),
        selected:
          "[&>button]:bg-primary [&>button]:text-primary-foreground [&>button]:hover:bg-primary",
        range_middle: "[&>button]:bg-accent! [&>button]:text-accent-foreground!",
        today: "[&>button]:font-semibold [&>button]:underline",
        outside: "text-muted-foreground",
        disabled: "text-muted-foreground opacity-50",
        hidden: "invisible",
        ...classNames,
      }}
      components={{ Chevron }}
      {...props}
    />
  );
}
