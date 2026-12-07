"use client";

import { type ReactNode, useState } from "react";
import { ConfirmDialog } from "./confirm-dialog";

/**
 * "Cancel" on a form page (10-interface.md UI-47): with unsaved changes it asks "Discard
 * changes?" before `leave` runs; without, it leaves at once. Render `dialog` inside the page.
 */
export function useDiscardChanges(
  dirty: boolean,
  leave: () => void,
): { cancel: () => void; dialog: ReactNode } {
  const [asking, setAsking] = useState(false);
  const cancel = () => (dirty ? setAsking(true) : leave());
  const dialog = (
    <ConfirmDialog
      open={asking}
      onOpenChange={setAsking}
      title="Discard changes?"
      description="The changes on this page are not saved."
      confirmLabel="Discard changes"
      destructive
      onConfirm={() => {
        leave();
        return Promise.resolve();
      }}
    />
  );
  return { cancel, dialog };
}
