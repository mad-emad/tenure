"use client";

import { DownloadMinimalisticIcon } from "@solar-icons/react/linear/download-minimalistic";
import { Button } from "@/components/ui/button";
import {
  DropdownMenu,
  DropdownMenuContent,
  DropdownMenuItem,
  DropdownMenuTrigger,
} from "@/components/ui/dropdown-menu";
import { ActionLabel, quietActionClasses } from "./page-header";

// "Export" in a page header: one button, the two file kinds in its menu. Each is a plain link, so
// the browser downloads the file through the one origin (API-64).
export function ExportMenu({ csvHref, excelHref }: { csvHref: string; excelHref: string }) {
  return (
    <DropdownMenu>
      <DropdownMenuTrigger asChild>
        <Button variant="outline" className={quietActionClasses}>
          <DownloadMinimalisticIcon aria-hidden />
          <ActionLabel>Export</ActionLabel>
        </Button>
      </DropdownMenuTrigger>
      <DropdownMenuContent align="end">
        <DropdownMenuItem asChild>
          <a href={csvHref} download>
            CSV
          </a>
        </DropdownMenuItem>
        <DropdownMenuItem asChild>
          <a href={excelHref} download>
            Excel
          </a>
        </DropdownMenuItem>
      </DropdownMenuContent>
    </DropdownMenu>
  );
}
