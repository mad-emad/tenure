"use client";

import { EyeClosedIcon } from "@solar-icons/react/linear/eye-closed";
import { EyeIcon } from "@solar-icons/react/linear/eye";
import { LetterIcon } from "@solar-icons/react/linear/letter";
import { LockKeyholeMinimalisticIcon } from "@solar-icons/react/linear/lock-keyhole-minimalistic";
import { type ComponentProps, useState } from "react";
import { IconButton } from "@/components/ui/icon-button";
import { Input } from "@/components/ui/input";

type CredentialProps = ComponentProps<typeof Input> & {
  label: string;
  type: "email" | "password";
};

// Retain the same input and registration when revealing a password so the browser
// can keep its value, selection and autocomplete relationship.
export function CredentialInput({ label, type, ...props }: CredentialProps) {
  const [visible, setVisible] = useState(false);
  const canReveal = type === "password";
  const SymbolIcon = canReveal ? LockKeyholeMinimalisticIcon : LetterIcon;
  return (
    <div className="relative flex items-center">
      <SymbolIcon
        aria-hidden
        className="pointer-events-none absolute start-4 size-5 text-muted-foreground"
      />
      <Input
        {...props}
        type={canReveal && visible ? "text" : type}
        className={canReveal ? "ps-11 pe-12" : "ps-11"}
      />
      {canReveal ? (
        <IconButton
          className="absolute end-1 size-11 text-muted-foreground"
          label={`${visible ? "Hide" : "Show"} ${label.toLowerCase()}`}
          aria-controls={props.id}
          disabled={props.disabled}
          onClick={() => setVisible(!visible)}
        >
          {visible ? (
            <EyeClosedIcon aria-hidden className="size-5" />
          ) : (
            <EyeIcon aria-hidden className="size-5" />
          )}
        </IconButton>
      ) : null}
    </div>
  );
}
