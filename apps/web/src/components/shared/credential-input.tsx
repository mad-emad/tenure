"use client";

import { EyeClosedIcon } from "@solar-icons/react/linear/eye-closed";
import { EyeIcon } from "@solar-icons/react/linear/eye";
import { type ComponentProps, useState } from "react";
import { IconButton } from "@/components/ui/icon-button";
import { Input } from "@/components/ui/input";

type CredentialProps = ComponentProps<typeof Input> & {
  label: string;
  type: "email" | "password";
};

// An email or a password field. It looks like every other field, with no symbol before the
// text; a password has the eye at its end. Revealing keeps the same input and registration, so
// the browser keeps its value, selection and autocomplete relationship.
export function CredentialInput({ label, type, ...props }: CredentialProps) {
  const [visible, setVisible] = useState(false);
  // A locked field has nothing to reveal, so it has no eye.
  const canReveal = type === "password" && props.disabled !== true;
  return (
    <div className="relative flex items-center">
      <Input
        {...props}
        type={canReveal && visible ? "text" : type}
        className={canReveal ? "pe-12" : undefined}
      />
      {canReveal ? (
        <IconButton
          className="absolute end-1 size-11 text-muted-foreground"
          label={`${visible ? "Hide" : "Show"} ${label.toLowerCase()}`}
          aria-controls={props.id}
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
