"use client";

import { MenuDotsIcon } from "@solar-icons/react/linear/menu-dots";
import {
  DropdownMenu,
  DropdownMenuContent,
  DropdownMenuItem,
  DropdownMenuTrigger,
} from "@/components/ui/dropdown-menu";
import { Button } from "@/components/ui/button";
import { IconButton } from "@/components/ui/icon-button";
import type { RowAction } from "./types";

// A row's actions at the end of the row (10-interface.md UI-41), hidden in print (UI-55): a menu,
// or the action itself when there is only one.
export function RowActions({ name, actions }: { name: string; actions: RowAction[] }) {
  if (actions.length === 0) {
    return null;
  }
  const [only] = actions;
  if (actions.length === 1 && only !== undefined) {
    // A menu that would hold one thing is that thing as a button: one press, not two.
    return (
      <Button
        variant={only.destructive === true ? "destructive" : "outline"}
        disabled={only.disabled}
        aria-label={`${only.label}: ${name}`}
        data-print="hide"
        className="h-8 px-3"
        onClick={only.onSelect}
      >
        {only.label}
      </Button>
    );
  }
  return (
    <DropdownMenu>
      <DropdownMenuTrigger asChild>
        <IconButton label={`Actions for ${name}`} tooltip={false} data-print="hide">
          <MenuDotsIcon aria-hidden />
        </IconButton>
      </DropdownMenuTrigger>
      <DropdownMenuContent align="end">
        {actions.map((action) => (
          <DropdownMenuItem
            key={action.label}
            destructive={action.destructive}
            disabled={action.disabled}
            onSelect={action.onSelect}
          >
            {action.label}
          </DropdownMenuItem>
        ))}
      </DropdownMenuContent>
    </DropdownMenu>
  );
}
