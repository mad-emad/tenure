"use client";

import { CheckIcon } from "@solar-icons/react/linear/check";
import { CopyIcon } from "@solar-icons/react/linear/copy";
import { type ReactNode, useEffect, useState } from "react";
import { IconButton } from "@/components/ui/icon-button";
import { cn } from "@/lib/utils";
import styles from "./command-block.module.css";

export type Step = {
  /** What the command does, in a few words. */
  does: string;
  command: string;
};

type Copied = { line: number; worked: boolean };

/** How long the tick stays after a copy, in milliseconds. */
const shown = 2000;

async function copy(command: string): Promise<boolean> {
  try {
    await navigator.clipboard.writeText(command);
    return true;
  } catch {
    // The clipboard is refused without a secure page or the person's permission.
    return false;
  }
}

/**
 * Commands to run in order, as a terminal shows them. Each line is copied on its own, because they
 * are run one at a time (the first needs the repository's address, the second is followed by an
 * edit). `children` is the step after the last command, in words.
 */
export function CommandBlock({ steps, children }: { steps: readonly Step[]; children: ReactNode }) {
  const [copied, setCopied] = useState<Copied | null>(null);
  useEffect(() => {
    if (copied === null) return undefined;
    const timer = window.setTimeout(() => {
      setCopied(null);
    }, shown);
    return () => {
      window.clearTimeout(timer);
    };
  }, [copied]);
  let said = "";
  if (copied !== null) said = copied.worked ? "Copied." : "Could not copy. Select the command.";
  return (
    <div className={cn(styles.block, "dark")}>
      <ol>
        {steps.map(({ does, command }, line) => {
          const done = copied?.line === line && copied.worked;
          return (
            <li key={command}>
              <span className={cn(styles.does, "font-mono")}># {does}</span>
              <code className="font-mono">{command}</code>
              <IconButton
                label={`Copy the command: ${command}`}
                tooltip={false}
                className={styles.copy}
                data-done={done}
                onClick={() => {
                  void copy(command).then((worked) => {
                    setCopied({ line, worked });
                  });
                }}
              >
                <CopyIcon aria-hidden />
                <CheckIcon aria-hidden />
              </IconButton>
            </li>
          );
        })}
        <li className={styles.then}>
          <p>{children}</p>
        </li>
      </ol>
      <output className="sr-only">{said}</output>
    </div>
  );
}
