"use client";

import { EnvelopeSimpleIcon } from "@phosphor-icons/react/dist/ssr/EnvelopeSimple";
import { EyeIcon } from "@phosphor-icons/react/dist/ssr/Eye";
import { EyeSlashIcon } from "@phosphor-icons/react/dist/ssr/EyeSlash";
import { LockKeyIcon } from "@phosphor-icons/react/dist/ssr/LockKey";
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
  const SymbolIcon = canReveal ? LockKeyIcon : EnvelopeSimpleIcon;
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
            <EyeSlashIcon aria-hidden className="size-5" />
          ) : (
            <EyeIcon aria-hidden className="size-5" />
          )}
        </IconButton>
      ) : null}
    </div>
  );
}
