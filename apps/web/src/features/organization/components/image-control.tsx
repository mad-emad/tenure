"use client";

import { GalleryIcon } from "@solar-icons/react/linear/gallery";
import { TrashBinTrashIcon } from "@solar-icons/react/linear/trash-bin-trash";
import { useState } from "react";
import { ConfirmDialog } from "@/components/shared/confirm-dialog";
import { FileUpload } from "@/components/shared/file-upload";
import { notify } from "@/components/shared/notify";
import { Button } from "@/components/ui/button";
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
// Removing asks first with a plain confirmation, as for any single attachment (X-33).
export function ImageControl({ label, url, onUpload, onRemove }: ImageControlProps) {
  const { organization } = useSession();
  const [confirming, setConfirming] = useState(false);
  const noun = label.toLowerCase();

  return (
    <div className="flex flex-col gap-3">
      {url === null ? (
        <div className="flex h-28 flex-col items-center justify-center gap-2 rounded-lg border border-dashed text-sm text-muted-foreground">
          <GalleryIcon aria-hidden className="size-6" />
          No {noun} yet.
        </div>
      ) : (
        <img
          src={url}
          alt={label}
          width={320}
          height={160}
          className="h-auto max-h-40 w-fit max-w-full rounded-md border object-contain"
        />
      )}
      {organization.isDemo ? (
        <p className="text-xs text-muted-foreground">Uploads are turned off in the demo.</p>
      ) : (
        <div className="flex flex-wrap items-start gap-2">
          <FileUpload
            kind="image"
            label={url === null ? `Upload ${noun}` : `Replace ${noun}`}
            remaining={1}
            onUpload={onUpload}
          />
          {url === null ? null : (
            <Button variant="ghost" onClick={() => setConfirming(true)}>
              <TrashBinTrashIcon aria-hidden />
              Remove
            </Button>
          )}
        </div>
      )}
      <ConfirmDialog
        open={confirming}
        onOpenChange={setConfirming}
        title={`Remove the ${noun}?`}
        description={`The ${noun} is deleted. You can upload a new one.`}
        confirmLabel={`Remove ${noun}`}
        destructive
        onConfirm={async () => {
          await onRemove();
          notify.success(`${label} removed.`);
        }}
      />
    </div>
  );
}
