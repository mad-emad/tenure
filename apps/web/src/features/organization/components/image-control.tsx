"use client";

import { useState } from "react";
import { FileUpload } from "@/components/shared/file-upload";
import { notify } from "@/components/shared/notify";
import { Button } from "@/components/ui/button";
import { problemMessage } from "@/lib/api/problem";
import { useSession } from "@/lib/session/session-provider";

type ImageControlProps = {
  /** "Logo", "Hero image", "Picture". */
  label: string;
  url: string | null;
  /** The owning endpoint's generated upload call. */
  onUpload: (file: File) => Promise<unknown>;
  onRemove: () => Promise<unknown>;
};

// One optional image of the Organization module (ORG-06, ORG-10, ORG-41 to ORG-43): the current
// image, the shared upload button and "Remove". A demo organization accepts no file (DEMO-43);
// its sample picker is not built yet, so the control says so instead of offering an upload.
export function ImageControl({ label, url, onUpload, onRemove }: ImageControlProps) {
  const { organization } = useSession();
  const [removing, setRemoving] = useState(false);

  async function remove() {
    setRemoving(true);
    try {
      await onRemove();
      notify.success(`${label} removed.`);
    } catch (error) {
      notify.error(problemMessage(error));
    } finally {
      setRemoving(false);
    }
  }

  return (
    <div className="flex flex-col gap-3">
      {url === null ? (
        <p className="text-sm text-muted-foreground">No {label.toLowerCase()} yet.</p>
      ) : (
        <img
          src={url}
          alt={label}
          className="max-h-40 w-fit max-w-full rounded-md border object-contain"
        />
      )}
      {organization.isDemo ? (
        <p className="text-xs text-muted-foreground">Uploads are turned off in the demo.</p>
      ) : (
        <div className="flex flex-wrap items-start gap-2">
          <FileUpload
            kind="image"
            label={
              url === null ? `Upload ${label.toLowerCase()}` : `Replace ${label.toLowerCase()}`
            }
            remaining={1}
            onUpload={onUpload}
          />
          {url === null ? null : (
            <Button variant="ghost" pending={removing} onClick={() => void remove()}>
              Remove
            </Button>
          )}
        </div>
      )}
    </div>
  );
}
