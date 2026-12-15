"use client";

import { GalleryIcon } from "@solar-icons/react/linear/gallery";
import { TrashBinMinimalisticIcon } from "@solar-icons/react/linear/trash-bin-minimalistic";
import { useState } from "react";
import { ConfirmDialog } from "@/components/shared/confirm-dialog";
import { EmptyState } from "@/components/shared/empty-state";
import { FileUpload } from "@/components/shared/file-upload";
import { notify } from "@/components/shared/notify";
import { SamplePicker } from "@/components/shared/sample-picker";
import { Button } from "@/components/ui/button";
import { useAddAssetPhoto, useDeleteAssetPhoto } from "@/lib/api/generated/assets/assets";
import type { AddAssetPhotoBody, AssetPhotoResponse } from "@/lib/api/generated/model";
import { problemMessage, refreshOnStateChanged } from "@/lib/api/problem";
import { useSession } from "@/lib/session/session-provider";
import { useInvalidateAssets } from "../hooks/use-invalidate-assets";
import { assetPictureSamples } from "../labels";

function PhotoGrid({
  assetName,
  photos,
  onDelete,
}: {
  assetName: string;
  photos: AssetPhotoResponse[];
  onDelete: (photo: AssetPhotoResponse) => void;
}) {
  if (photos.length === 0) {
    return <EmptyState icon={GalleryIcon} title="No photos attached yet." />;
  }
  return (
    <ul className="grid gap-4 sm:grid-cols-2 lg:grid-cols-3">
      {photos.map((photo) => (
        <li key={photo.id} className="flex flex-col gap-2 rounded-lg border p-3">
          <img
            src={photo.url}
            alt={`${assetName} — ${photo.fileName}`}
            width={320}
            height={240}
            className="h-auto w-full rounded-md object-cover"
          />
          <div className="flex items-center justify-between gap-2">
            <a
              href={photo.url}
              download
              className="min-w-0 flex-1 truncate text-sm font-medium underline underline-offset-4"
            >
              {photo.fileName}
            </a>
            <Button
              type="button"
              variant="ghost"
              aria-label={`Remove photo ${photo.fileName}`}
              onClick={() => onDelete(photo)}
            >
              <TrashBinMinimalisticIcon aria-hidden className="size-4" />
              Remove
            </Button>
          </div>
        </li>
      ))}
    </ul>
  );
}

function PhotoUploader({
  isDemo,
  remaining,
  pending,
  onPickSample,
  onUploadFile,
}: {
  isDemo: boolean;
  remaining: number;
  pending: boolean;
  onPickSample: (key: string) => void;
  onUploadFile: (file: File) => Promise<void>;
}) {
  if (!isDemo) {
    return (
      <FileUpload
        kind="image"
        label="Add photo"
        remaining={remaining}
        disabled={pending}
        onUpload={onUploadFile}
      />
    );
  }
  if (remaining === 0) {
    return <p className="text-sm text-muted-foreground">Five photos attached.</p>;
  }
  return (
    <SamplePicker
      samples={assetPictureSamples}
      description="Attach a built-in sample picture in the demo."
      pending={pending}
      onPick={onPickSample}
    />
  );
}

export function AssetPhotos({
  assetId,
  assetName,
  photos,
}: {
  assetId: string;
  assetName: string;
  photos: AssetPhotoResponse[];
}) {
  const { organization } = useSession();
  const invalidate = useInvalidateAssets();
  const onError = (error: unknown) =>
    refreshOnStateChanged(error, () => invalidate({ id: assetId }));
  const add = useAddAssetPhoto({ mutation: { onError } });
  const remove = useDeleteAssetPhoto({ mutation: { onError } });
  const [deleting, setDeleting] = useState<AssetPhotoResponse | null>(null);
  const [sampleError, setSampleError] = useState("");
  const remaining = Math.max(0, 5 - photos.length);

  async function upload(data: AddAssetPhotoBody) {
    await add.mutateAsync({ id: assetId, data });
    await invalidate({ id: assetId });
    notify.success("Photo added.");
  }

  async function pickSample(sampleKey: string) {
    setSampleError("");
    try {
      await upload({ sampleKey });
    } catch (error) {
      setSampleError(problemMessage(error));
    }
  }

  return (
    <section aria-labelledby="asset-photos-heading" className="flex flex-col gap-4">
      <h2 id="asset-photos-heading" className="text-base font-semibold">
        Photos ({photos.length}/5)
      </h2>
      <PhotoGrid assetName={assetName} photos={photos} onDelete={setDeleting} />
      <PhotoUploader
        isDemo={organization.isDemo}
        remaining={remaining}
        pending={add.isPending}
        onPickSample={(key) => void pickSample(key)}
        onUploadFile={(file) => upload({ file })}
      />
      {sampleError && (
        <p role="alert" className="text-sm text-danger-foreground">
          {sampleError}
        </p>
      )}
      {deleting !== null && (
        <ConfirmDialog
          open
          onOpenChange={(open) => {
            remove.reset();
            if (!open) setDeleting(null);
          }}
          title="Remove this photo?"
          description="The photo will be removed from the asset."
          confirmLabel="Remove photo"
          destructive
          pending={remove.isPending}
          error={remove.isError ? problemMessage(remove.error, "photo") : undefined}
          onConfirm={async () => {
            await remove.mutateAsync({ id: assetId, photoId: deleting.id });
            await invalidate({ id: assetId });
            notify.success("Photo removed.");
          }}
        />
      )}
    </section>
  );
}
