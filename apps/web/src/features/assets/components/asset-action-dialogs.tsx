"use client";

import { zodResolver } from "@hookform/resolvers/zod";
import { useState } from "react";
import { useForm } from "react-hook-form";
import { ConfirmDialog } from "@/components/shared/confirm-dialog";
import { Field } from "@/components/shared/field";
import { FormDialog } from "@/components/shared/form-dialog";
import { notify } from "@/components/shared/notify";
import { type PersonOption, PersonPicker } from "@/components/shared/person-picker";
import {
  useAssignAsset,
  useDeleteAsset,
  useDisposeAsset,
  useMarkAssetLost,
  useReturnAsset,
  useReturnAssetFromMaintenance,
  useSendAssetToMaintenance,
} from "@/lib/api/generated/assets/assets";
import type { AssetCondition } from "@/lib/api/generated/model";
import { useListEmployees } from "@/lib/api/generated/people/people";
import { applyProblemDetails, problemMessage, refreshOnStateChanged } from "@/lib/api/problem";
import { useInvalidateAssets } from "../hooks/use-invalidate-assets";
import { assetConditionOptions } from "../labels";
import {
  type AssetNoteFormValues,
  assetNoteSchema,
  type AssignAssetFormValues,
  assignAssetSchema,
  type ReturnAssetFormInput,
  type ReturnAssetFormOutput,
  returnAssetSchema,
} from "../schemas";

export type AssetActionTarget = {
  id: string;
  name: string;
  condition: AssetCondition;
  holderId: string | null;
};

export type AssetActionKind =
  | "assign"
  | "return"
  | "maintenance"
  | "backFromMaintenance"
  | "markLost"
  | "dispose"
  | "delete";

function AssignAssetDialog({ asset, onClose }: { asset: AssetActionTarget; onClose: () => void }) {
  const invalidate = useInvalidateAssets();
  const assign = useAssignAsset();
  const [search, setSearch] = useState("");
  const [selected, setSelected] = useState<PersonOption | null>(null);
  const employees = useListEmployees({ q: search, pageSize: 15 });
  const people: PersonOption[] = (employees.data?.items ?? []).map((person) => ({
    id: person.id,
    displayName: person.name,
    secondary: person.employeeNumber,
    pictureUrl: person.pictureUrl,
  }));

  const form = useForm<AssignAssetFormValues>({
    resolver: zodResolver(assignAssetSchema),
    defaultValues: { holderId: "", note: "" },
  });

  return (
    <FormDialog
      open
      onOpenChange={(open) => {
        if (!open) onClose();
      }}
      title={`Assign ${asset.name}`}
      description="Choose an employee whose employment has not ended."
      submitLabel="Assign asset"
      form={form}
      onSubmit={async (data) => {
        try {
          await assign.mutateAsync({ id: asset.id, data });
          await invalidate({ id: asset.id, employeeIds: [data.holderId] });
          notify.success("Asset assigned.");
          onClose();
        } catch (error) {
          refreshOnStateChanged(error, () => invalidate({ id: asset.id }));
          applyProblemDetails(form, error);
        }
      }}
    >
      <Field
        control={form.control}
        name="holderId"
        variant="custom"
        label="Employee"
        required
        render={(field, control) => (
          <PersonPicker
            {...control}
            value={selected?.id === field.value ? selected : null}
            people={people}
            loading={employees.isPending}
            onSearch={setSearch}
            onChange={(person) => {
              setSelected(person);
              field.onChange(person?.id ?? "");
            }}
          />
        )}
      />
      <Field control={form.control} name="note" variant="textarea" label="Note" />
    </FormDialog>
  );
}

function ReturnAssetDialog({ asset, onClose }: { asset: AssetActionTarget; onClose: () => void }) {
  const invalidate = useInvalidateAssets();
  const returnAsset = useReturnAsset();
  const form = useForm<ReturnAssetFormInput, unknown, ReturnAssetFormOutput>({
    resolver: zodResolver(returnAssetSchema),
    defaultValues: { condition: asset.condition, note: "" },
  });

  return (
    <FormDialog
      open
      onOpenChange={(open) => {
        if (!open) onClose();
      }}
      title={`Return ${asset.name}`}
      description="Unassigns the asset and marks it available again."
      submitLabel="Return asset"
      form={form}
      onSubmit={async (data) => {
        try {
          await returnAsset.mutateAsync({ id: asset.id, data });
          await invalidate({
            id: asset.id,
            employeeIds: asset.holderId ? [asset.holderId] : [],
          });
          notify.success("Asset returned.");
          onClose();
        } catch (error) {
          refreshOnStateChanged(error, () => invalidate({ id: asset.id }));
          applyProblemDetails(form, error);
        }
      }}
    >
      <Field
        control={form.control}
        name="condition"
        variant="select"
        label="Condition on return"
        options={assetConditionOptions}
      />
      <Field control={form.control} name="note" variant="textarea" label="Note" />
    </FormDialog>
  );
}

const transitionMeta: Record<
  "maintenance" | "backFromMaintenance" | "markLost" | "dispose",
  { title: string; description: string; submitLabel: string; successMessage: string }
> = {
  maintenance: {
    title: "Send to maintenance",
    description: "If currently assigned, the asset will be returned automatically first.",
    submitLabel: "Send to maintenance",
    successMessage: "Asset sent to maintenance.",
  },
  backFromMaintenance: {
    title: "Back from maintenance",
    description: "Marks the asset available for assignment again.",
    submitLabel: "Mark available",
    successMessage: "Asset returned from maintenance.",
  },
  markLost: {
    title: "Mark asset lost",
    description:
      "This status is final. If currently assigned, the asset will be returned automatically.",
    submitLabel: "Mark lost",
    successMessage: "Asset marked lost.",
  },
  dispose: {
    title: "Dispose asset",
    description:
      "This status is final. If currently assigned, the asset will be returned automatically.",
    submitLabel: "Dispose asset",
    successMessage: "Asset disposed.",
  },
};

function AssetTransitionDialog({
  asset,
  kind,
  onClose,
}: {
  asset: AssetActionTarget;
  kind: "maintenance" | "backFromMaintenance" | "markLost" | "dispose";
  onClose: () => void;
}) {
  const invalidate = useInvalidateAssets();
  const sendMaint = useSendAssetToMaintenance();
  const backMaint = useReturnAssetFromMaintenance();
  const markLost = useMarkAssetLost();
  const dispose = useDisposeAsset();
  const meta = transitionMeta[kind];
  const form = useForm<AssetNoteFormValues>({
    resolver: zodResolver(assetNoteSchema),
    defaultValues: { note: "" },
  });

  return (
    <FormDialog
      open
      onOpenChange={(open) => {
        if (!open) onClose();
      }}
      title={`${meta.title}: ${asset.name}`}
      description={meta.description}
      submitLabel={meta.submitLabel}
      form={form}
      onSubmit={async (data) => {
        try {
          if (kind === "maintenance") {
            await sendMaint.mutateAsync({ id: asset.id, data });
          } else if (kind === "backFromMaintenance") {
            await backMaint.mutateAsync({ id: asset.id, data });
          } else if (kind === "markLost") {
            await markLost.mutateAsync({ id: asset.id, data });
          } else {
            await dispose.mutateAsync({ id: asset.id, data });
          }
          await invalidate({
            id: asset.id,
            employeeIds: asset.holderId ? [asset.holderId] : [],
          });
          notify.success(meta.successMessage);
          onClose();
        } catch (error) {
          refreshOnStateChanged(error, () => invalidate({ id: asset.id }));
          applyProblemDetails(form, error);
        }
      }}
    >
      <Field control={form.control} name="note" variant="textarea" label="Note" />
    </FormDialog>
  );
}

export function AssetActionDialog({
  asset,
  kind,
  onClose,
  onDeleted,
}: {
  asset: AssetActionTarget;
  kind: AssetActionKind;
  onClose: () => void;
  onDeleted?: () => void;
}) {
  const invalidate = useInvalidateAssets();
  const remove = useDeleteAsset();

  if (kind === "assign") {
    return <AssignAssetDialog asset={asset} onClose={onClose} />;
  }
  if (kind === "return") {
    return <ReturnAssetDialog asset={asset} onClose={onClose} />;
  }
  if (kind === "delete") {
    return (
      <ConfirmDialog
        open
        variant="typed"
        recordName={asset.name}
        onOpenChange={(open) => {
          remove.reset();
          if (!open) onClose();
        }}
        title={`Delete ${asset.name}?`}
        description="This permanently removes the asset, its history and its photos. Assigned assets cannot be deleted."
        confirmLabel="Delete asset"
        pending={remove.isPending}
        error={remove.isError ? problemMessage(remove.error, "asset") : undefined}
        onConfirm={async () => {
          await remove.mutateAsync({ id: asset.id });
          await invalidate({ id: asset.id });
          notify.success("Asset deleted.");
          onDeleted?.();
        }}
      />
    );
  }
  return <AssetTransitionDialog asset={asset} kind={kind} onClose={onClose} />;
}
