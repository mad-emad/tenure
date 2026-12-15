"use client";

import { GalleryRemoveIcon } from "@solar-icons/react/linear/gallery-remove";
import { CheckCircleIcon } from "@solar-icons/react/linear/check-circle";
import { zodResolver } from "@hookform/resolvers/zod";
import { useState } from "react";
import { useForm } from "react-hook-form";
import { ConfirmDialog } from "@/components/shared/confirm-dialog";
import { Field } from "@/components/shared/field";
import { FileUpload } from "@/components/shared/file-upload";
import { FormDialog } from "@/components/shared/form-dialog";
import { notify } from "@/components/shared/notify";
import { SamplePicker } from "@/components/shared/sample-picker";
import { Button } from "@/components/ui/button";
import {
  Dialog,
  DialogContent,
  DialogDescription,
  DialogHeader,
  DialogTitle,
} from "@/components/ui/dialog";
import type { GetEmployeeProfileResponse } from "@/lib/api/generated/model";
import {
  useChangeMyPicture,
  useRemoveMyPicture,
  useUpdateMyProfile,
} from "@/lib/api/generated/people/people";
import { applyProblemDetails } from "@/lib/api/problem";
import { useSession } from "@/lib/session/session-provider";
import { useInvalidatePeople } from "../hooks/use-invalidate-people";
import { type ContactValues, contactSchema } from "../schemas";

type DialogProps = { profile: GetEmployeeProfileResponse; onClose: () => void };

/** A person's own contact details and emergency contact (PPL-03). */
export function ContactDialog({ profile, onClose }: DialogProps) {
  const invalidate = useInvalidatePeople(profile.id);
  const update = useUpdateMyProfile({ mutation: { onSuccess: invalidate } });
  const form = useForm({
    resolver: zodResolver(contactSchema),
    defaultValues: {
      phone: profile.phone,
      personalEmail: profile.personalEmail,
      address: profile.address,
      emergencyContactName: profile.emergencyContactName,
      emergencyContactPhone: profile.emergencyContactPhone,
      emergencyContactRelation: profile.emergencyContactRelation,
    } satisfies ContactValues,
  });
  async function submit(values: ContactValues) {
    try {
      await update.mutateAsync({ data: values });
      notify.success("Contact details saved.");
      onClose();
    } catch (error) {
      applyProblemDetails(form, error);
    }
  }
  const { control } = form;
  return (
    <FormDialog
      open
      onOpenChange={(open) => (open ? undefined : onClose())}
      title="Edit contact details"
      form={form}
      onSubmit={submit}
      submitLabel="Save"
    >
      <Field variant="text" type="tel" control={control} name="phone" label="Phone" />
      <Field
        variant="text"
        type="email"
        control={control}
        name="personalEmail"
        label="Personal email"
      />
      <Field variant="textarea" control={control} name="address" label="Address" />
      <Field
        variant="text"
        control={control}
        name="emergencyContactName"
        label="Emergency contact name"
      />
      <Field
        variant="text"
        type="tel"
        control={control}
        name="emergencyContactPhone"
        label="Emergency contact phone"
      />
      <Field
        variant="text"
        control={control}
        name="emergencyContactRelation"
        label="Emergency contact relationship"
      />
    </FormDialog>
  );
}

/** The avatar samples a demo organization picks from instead of uploading (DEMO-43, DEMO-44). */
const avatarSamples = [1, 2, 3, 4].map((n) => ({
  key: `sample/avatar-${String(n)}.png`,
  label: `Sample ${String(n)}`,
}));

// A person's own picture (PPL-03): upload an image, or in a demo organization pick a sample.
export function PictureDialog({
  profile,
  onClose,
}: {
  profile: Pick<GetEmployeeProfileResponse, "id" | "pictureUrl">;
  onClose: () => void;
}) {
  const demo = useSession().organization.isDemo;
  const invalidate = useInvalidatePeople(profile.id);
  const change = useChangeMyPicture({ mutation: { onSuccess: invalidate } });
  const remove = useRemoveMyPicture({ mutation: { onSuccess: invalidate } });
  const [removing, setRemoving] = useState(false);

  async function save(data: { file: File } | { sampleKey: string }) {
    await change.mutateAsync({ data });
    notify.success("Picture changed.");
    onClose();
  }
  // Removing asks first (X-33); a refusal stays in the confirmation.
  async function clear() {
    await remove.mutateAsync();
    notify.success("Picture removed.");
    onClose();
  }

  return (
    <Dialog open onOpenChange={(open) => (open ? undefined : onClose())}>
      <DialogContent size="sm">
        <DialogHeader>
          <DialogTitle>Change picture</DialogTitle>
          <DialogDescription>
            {demo ? "Choose a sample picture." : "Your picture is shown wherever your name is."}
          </DialogDescription>
        </DialogHeader>
        {demo ? (
          <SamplePicker
            samples={avatarSamples}
            pending={change.isPending}
            onPick={(key) => void save({ sampleKey: key }).catch(notify.problem)}
          />
        ) : (
          <FileUpload kind="image" label="Upload picture" onUpload={(file) => save({ file })} />
        )}
        <div className="flex flex-col-reverse gap-2 sm:flex-row sm:justify-end">
          {profile.pictureUrl === null ? null : (
            <Button variant="outline" onClick={() => setRemoving(true)}>
              <GalleryRemoveIcon aria-hidden />
              Remove picture
            </Button>
          )}
          <Button variant="outline" onClick={onClose}>
            <CheckCircleIcon aria-hidden />
            Done
          </Button>
        </div>
        <ConfirmDialog
          open={removing}
          onOpenChange={setRemoving}
          title="Remove your picture?"
          description="Your initials are shown in its place."
          confirmLabel="Remove picture"
          destructive
          onConfirm={clear}
        />
      </DialogContent>
    </Dialog>
  );
}
