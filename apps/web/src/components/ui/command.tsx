"use client";

import { Command as CommandPrimitive } from "cmdk";
import { MagnifierIcon } from "@solar-icons/react/linear/magnifier";
import type { ComponentProps, ReactNode } from "react";
import { cn } from "@/lib/utils";
import { ScrollArea } from "./scroll-area";

// cmdk gives the input combobox and listbox semantics with aria-activedescendant (A11Y-18). It
// paints nothing of its own: it takes the surface it sits on, the glass of a picker or a dialog.
export function Command({ className, ...props }: ComponentProps<typeof CommandPrimitive>) {
  return (
    <CommandPrimitive
      data-slot="command"
      className={cn("flex size-full flex-col overflow-hidden", className)}
      {...props}
    />
  );
}

export function CommandInput({
  className,
  end,
  ...props
}: ComponentProps<typeof CommandPrimitive.Input> & {
  /** Shown at the end of the field row, such as the key that closes it. */
  end?: ReactNode;
}) {
  return (
    // The field row lines its icon up with the rows' icons below (both 18 px in, 20 px wide).
    <div className="flex h-14 shrink-0 items-center gap-3 border-b px-4.5">
      <MagnifierIcon aria-hidden className="size-5 shrink-0 text-muted-foreground" />
      <CommandPrimitive.Input
        className={cn(
          "flex h-10 w-full min-w-0 bg-transparent text-sm outline-none placeholder:text-muted-foreground disabled:opacity-50",
          className,
        )}
        {...props}
      />
      {end}
    </div>
  );
}

// The list grows with its results up to 320 px, then scrolls inside the shared scroll area, so
// its bar floats and shows only while in use; cmdk scrolls the active row into view through it.
export function CommandList({ className, ...props }: ComponentProps<typeof CommandPrimitive.List>) {
  return (
    <ScrollArea className="max-h-80" viewportClassName="scroll-py-2">
      <CommandPrimitive.List className={cn("overflow-x-hidden", className)} {...props} />
    </ScrollArea>
  );
}

export function CommandEmpty(props: ComponentProps<typeof CommandPrimitive.Empty>) {
  return <CommandPrimitive.Empty className="py-6 text-center text-sm" {...props} />;
}

export function CommandLoading(props: ComponentProps<typeof CommandPrimitive.Loading>) {
  return (
    <CommandPrimitive.Loading
      className="py-6 text-center text-sm text-muted-foreground"
      {...props}
    />
  );
}

export function CommandGroup({
  className,
  ...props
}: ComponentProps<typeof CommandPrimitive.Group>) {
  return (
    <CommandPrimitive.Group
      className={cn(
        // Headings and rows are the sidebar's: 32 px labels, 40 px rows, 10 px in, 12 px gaps. A row
        // of two lines grows past 40 px and keeps 6 px above and below.
        "overflow-hidden px-2 pb-2 text-foreground first:pt-2 [&_[cmdk-group-heading]]:flex [&_[cmdk-group-heading]]:h-8 [&_[cmdk-group-heading]]:items-center [&_[cmdk-group-heading]]:px-2.5 [&_[cmdk-group-heading]]:text-xs [&_[cmdk-group-heading]]:font-medium [&_[cmdk-group-heading]]:text-muted-foreground",
        className,
      )}
      {...props}
    />
  );
}

export function CommandItem({ className, ...props }: ComponentProps<typeof CommandPrimitive.Item>) {
  return (
    <CommandPrimitive.Item
      className={cn(
        "relative flex min-h-10 cursor-default items-center gap-3 rounded-md px-2.5 py-1.5 text-sm outline-none select-none data-[disabled=true]:pointer-events-none data-[disabled=true]:text-muted-foreground data-[selected=true]:bg-accent data-[selected=true]:text-accent-foreground [&_svg]:shrink-0 [&_svg:not([class*='size-'])]:size-5",
        className,
      )}
      {...props}
    />
  );
}
