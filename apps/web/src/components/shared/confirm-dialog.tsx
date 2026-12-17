"use client";

import { CloseIcon } from "@solar-icons/react/linear/close";
import { useRef, useState } from "react";
import { Button } from "@/components/ui/button";
import {
  Dialog,
  DialogContent,
  DialogDescription,
  DialogHeader,
  DialogTitle,
  phoneDrawer,
} from "@/components/ui/dialog";
import { Input } from "@/components/ui/input";
import { problemMessage } from "@/lib/api/problem";
import { ActionIcon, actionWord } from "./action-icon";
import { actionWidth } from "./form-actions";
import { FieldFrame } from "./field-frame";

type Base = {
  open: boolean;
  onOpenChange: (open: boolean) => void;
  /** Names the action and the record: "Delete department Research?" */
  title: string;
  /** What will happen and whether it can be undone. */
  description: string;
  /** Repeats the verb: "Delete department". */
  confirmLabel: string;
  /** Removes or ends something; the default for `typed`. */
  destructive?: boolean;
  /** The caller's own request state; without it the dialog tracks `onConfirm` itself. */
  pending?: boolean;
  /** The caller's refusal message; without it a failed `onConfirm` shows `problemMessage`. */
  error?: string | undefined;
  /** Runs the action. The dialog closes when it resolves and stays open when it throws. */
  onConfirm: () => Promise<unknown>;
};

export type ConfirmDialogProps = Base &
  (
    | { variant?: "plain" }
    | { variant: "typed"; /** The name to type, exactly. */ recordName: string }
  );

/** Whether the typed text confirms the name: exact, ignoring outer spaces and letter case (UI-29). */
export function typedNameMatches(typed: string, name: string): boolean {
  return typed.trim().toLocaleLowerCase("en-US") === name.trim().toLocaleLowerCase("en-US");
}

// The dialog's own state: the typed name, the running action and its refusal.
function useConfirm(props: ConfirmDialogProps) {
  const [typed, setTyped] = useState("");
  const [running, setRunning] = useState(false);
  const [failure, setFailure] = useState<string | null>(null);
  const pending = props.pending === true || running;

  function change(next: boolean) {
    if (pending) {
      return;
    }
    if (!next) {
      setTyped("");
      setFailure(null);
    }
    props.onOpenChange(next);
  }

  async function confirm() {
    setRunning(true);
    setFailure(null);
    try {
      await props.onConfirm();
      setRunning(false);
      setTyped("");
      props.onOpenChange(false);
    } catch (caught) {
      setRunning(false);
      setFailure(problemMessage(caught));
    }
  }

  return { typed, setTyped, pending, error: props.error ?? failure ?? undefined, change, confirm };
}

// The one confirmation dialog (10-interface.md UI-28, UI-29). `typed` asks for the record's name
// and starts in that field; `plain` starts on "Cancel". While the action runs both buttons are
// disabled; a refusal keeps the dialog open with the message above the buttons.
export function ConfirmDialog(props: ConfirmDialogProps) {
  const recordName = props.variant === "typed" ? props.recordName : null;
  const { typed, setTyped, pending, error, change, confirm } = useConfirm(props);
  const cancelRef = useRef<HTMLButtonElement>(null);
  const fieldRef = useRef<HTMLInputElement>(null);
  const confirmable = recordName === null || typedNameMatches(typed, recordName);
  const destructive = props.destructive ?? recordName !== null;

  return (
    <Dialog open={props.open} onOpenChange={change}>
      <DialogContent
        size="sm"
        onOpenAutoFocus={(event) => {
          if (recordName === null) {
            event.preventDefault();
            cancelRef.current?.focus();
          } else if (!phoneDrawer()) {
            // On a phone the dialog is a drawer, and no drawer opens with the keyboard up.
            event.preventDefault();
            fieldRef.current?.focus();
          }
        }}
      >
        <DialogHeader>
          <DialogTitle>{props.title}</DialogTitle>
          <DialogDescription>{props.description}</DialogDescription>
        </DialogHeader>
        {recordName === null ? null : (
          <FieldFrame label={`Type ${recordName} to confirm`}>
            {(control) => (
              <Input
                {...control}
                ref={fieldRef}
                autoComplete="off"
                value={typed}
                disabled={pending}
                onChange={(event) => setTyped(event.target.value)}
              />
            )}
          </FieldFrame>
        )}
        {error === undefined ? null : (
          <p role="alert" className="text-sm text-danger-foreground">
            {error}
          </p>
        )}
        <div className="flex flex-col-reverse gap-2 sm:flex-row sm:justify-end">
          <Button
            ref={cancelRef}
            variant="outline"
            className={actionWidth}
            disabled={pending}
            onClick={() => change(false)}
          >
            <CloseIcon aria-hidden />
            Cancel
          </Button>
          <Button
            variant={destructive ? "destructive" : "default"}
            className={actionWidth}
            aria-label={props.confirmLabel}
            pending={pending}
            disabled={!confirmable}
            onClick={() => void confirm()}
          >
            <ActionIcon label={props.confirmLabel} />
            {actionWord(props.confirmLabel)}
          </Button>
        </div>
      </DialogContent>
    </Dialog>
  );
}
