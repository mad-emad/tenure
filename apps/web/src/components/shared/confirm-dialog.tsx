"use client";

import { useRef, useState } from "react";
import { Button } from "@/components/ui/button";
import {
  Dialog,
  DialogContent,
  DialogDescription,
  DialogHeader,
  DialogTitle,
} from "@/components/ui/dialog";
import { Input } from "@/components/ui/input";
import { problemMessage } from "@/lib/api/problem";
import { Field } from "./field";
import { notify } from "./notify";

export type ConfirmDialogProps = {
  open: boolean;
  onOpenChange: (open: boolean) => void;
  /** Names the action and the record: "Delete department Research?" */
  title: string;
  /** What will happen and whether it can be undone. */
  description: string;
  /** Repeats the verb: "Delete department". */
  confirmLabel: string;
  /** Removes or ends something: the confirm button is `destructive`. */
  destructive?: boolean;
  /** `typed` asks for the record's name before an irreversible delete (UI-29). */
  typedName?: string;
  /** The record's kind for the "in use" sentence (X-32): "department". */
  recordKind?: string;
  /** Shown as a success toast after the action succeeds. */
  successMessage?: string;
  onConfirm: () => Promise<unknown>;
};

/** Whether the typed text confirms the name: exact, ignoring outer spaces and letter case. */
export function typedNameMatches(typed: string, name: string): boolean {
  return typed.trim().toLocaleLowerCase("en-US") === name.trim().toLocaleLowerCase("en-US");
}

function TypedNameField({
  name,
  value,
  disabled,
  onChange,
}: {
  name: string;
  value: string;
  disabled: boolean;
  onChange: (value: string) => void;
}) {
  return (
    <Field label={`Type ${name} to confirm`}>
      {(control) => (
        <Input
          autoComplete="off"
          value={value}
          disabled={disabled}
          onChange={(event) => onChange(event.target.value)}
          {...control}
        />
      )}
    </Field>
  );
}

function ConfirmButton(props: {
  label: string;
  destructive: boolean;
  pending: boolean;
  disabled: boolean;
  onClick: () => void;
}) {
  return (
    <Button
      variant={props.destructive ? "destructive" : "default"}
      pending={props.pending}
      disabled={props.disabled}
      onClick={props.onClick}
    >
      {props.label}
    </Button>
  );
}

// The dialog's state: the typed name, the running request and the server's refusal.
function useConfirm(props: ConfirmDialogProps) {
  const [typed, setTyped] = useState("");
  const [pending, setPending] = useState(false);
  const [error, setError] = useState<string | null>(null);

  function change(next: boolean) {
    if (pending) {
      return;
    }
    if (!next) {
      setTyped("");
      setError(null);
    }
    props.onOpenChange(next);
  }

  async function confirm() {
    setPending(true);
    setError(null);
    try {
      await props.onConfirm();
      setPending(false);
      setTyped("");
      props.onOpenChange(false);
      if (props.successMessage !== undefined) {
        notify.success(props.successMessage);
      }
    } catch (caught) {
      setPending(false);
      setError(problemMessage(caught, props.recordKind));
    }
  }

  return { typed, setTyped, pending, error, change, confirm };
}

// The one confirmation dialog (10-interface.md UI-28, UI-29). While the action runs both buttons
// are disabled; a refusal keeps the dialog open with the server's message above the buttons.
export function ConfirmDialog(props: ConfirmDialogProps) {
  const { open, title, description, confirmLabel, destructive = false, typedName } = props;
  const { typed, setTyped, pending, error, change, confirm } = useConfirm(props);
  const cancelRef = useRef<HTMLButtonElement>(null);
  const confirmable = typedName === undefined || typedNameMatches(typed, typedName);

  return (
    <Dialog open={open} onOpenChange={change}>
      <DialogContent
        size="sm"
        onOpenAutoFocus={(event) => {
          if (typedName === undefined) {
            event.preventDefault();
            cancelRef.current?.focus();
          }
        }}
      >
        <DialogHeader>
          <DialogTitle>{title}</DialogTitle>
          <DialogDescription>{description}</DialogDescription>
        </DialogHeader>
        {typedName === undefined ? null : (
          <TypedNameField name={typedName} value={typed} disabled={pending} onChange={setTyped} />
        )}
        {error === null ? null : (
          <p role="alert" className="text-sm text-danger-foreground">
            {error}
          </p>
        )}
        <div className="flex flex-col-reverse gap-2 sm:flex-row sm:justify-end">
          <Button
            ref={cancelRef}
            variant="outline"
            disabled={pending}
            onClick={() => change(false)}
          >
            Cancel
          </Button>
          <ConfirmButton
            label={confirmLabel}
            destructive={destructive}
            pending={pending}
            disabled={!confirmable}
            onClick={() => void confirm()}
          />
        </div>
      </DialogContent>
    </Dialog>
  );
}
