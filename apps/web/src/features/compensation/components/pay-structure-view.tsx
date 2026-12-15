"use client";

import { AddCircleIcon } from "@solar-icons/react/linear/add-circle";
import { WalletMoneyIcon } from "@solar-icons/react/linear/wallet-money";
import { AddIcon } from "@solar-icons/react/linear/add";
import { PenIcon } from "@solar-icons/react/linear/pen";
import { TrashBinMinimalisticIcon } from "@solar-icons/react/linear/trash-bin-minimalistic";
import { useState } from "react";
import { ConfirmDialog } from "@/components/shared/confirm-dialog";
import { DetailList } from "@/components/shared/detail-list";
import { EmptyState } from "@/components/shared/empty-state";
import { Money } from "@/components/shared/format";
import { notify } from "@/components/shared/notify";
import { Button } from "@/components/ui/button";
import { SectionCard } from "@/components/shared/section-card";
import { IconButton } from "@/components/ui/icon-button";
import {
  Table,
  TableBody,
  TableCell,
  TableHead,
  TableHeader,
  TableRow,
} from "@/components/ui/table";
import { useRemoveComponentAssignment } from "@/lib/api/generated/compensation/compensation";
import type {
  PayStructureResponse,
  PayStructureResponseAssignment,
} from "@/lib/api/generated/model";
import { useInvalidatePayStructures } from "../hooks/use-invalidate-compensation";
import { componentKindLabels, formatPercentage, paymentMethodLabels } from "../labels";
import {
  AddComponentAssignmentDialog,
  EditComponentAssignmentDialog,
} from "./component-assignment-dialog";
import { EditPayStructureDialog } from "./edit-pay-structure-dialog";

type DialogState =
  | { kind: "none" }
  | { kind: "editBase" }
  | { kind: "add" }
  | { kind: "editAssignment"; assignment: PayStructureResponseAssignment }
  | { kind: "removeAssignment"; assignment: PayStructureResponseAssignment };

function calculationText(assignment: PayStructureResponseAssignment): string {
  if (assignment.calculation === "percentage" && assignment.percentage !== null) {
    return `${formatPercentage(assignment.percentage)} of basic`;
  }
  return "Flat";
}

function ComponentsTable({
  components,
  canEdit,
  onEdit,
  onRemove,
}: {
  components: PayStructureResponseAssignment[];
  canEdit: boolean;
  onEdit: (assignment: PayStructureResponseAssignment) => void;
  onRemove: (assignment: PayStructureResponseAssignment) => void;
}) {
  return (
    <div className="overflow-x-auto">
      <Table>
        <TableHeader>
          <TableRow>
            <TableHead>Component</TableHead>
            <TableHead>Kind</TableHead>
            <TableHead>Calculation</TableHead>
            <TableHead className="text-end">Monthly amount</TableHead>
            {canEdit ? <TableHead className="text-end">Actions</TableHead> : null}
          </TableRow>
        </TableHeader>
        <TableBody>
          {components.map((item) => (
            <TableRow key={item.id}>
              <TableCell>
                <span className="font-medium">{item.name}</span>
                {item.isActive ? null : (
                  <span className="ms-2 text-xs text-muted-foreground">(Switched off)</span>
                )}
              </TableCell>
              <TableCell>{componentKindLabels[item.kind]}</TableCell>
              <TableCell className="text-muted-foreground">{calculationText(item)}</TableCell>
              <TableCell className="text-end">
                <Money amount={item.lineAmount} />
              </TableCell>
              {canEdit ? (
                <TableCell className="text-end">
                  <div className="inline-flex items-center justify-end gap-1">
                    <IconButton label={`Edit ${item.name}`} onClick={() => onEdit(item)}>
                      <PenIcon aria-hidden />
                    </IconButton>
                    <IconButton label={`Remove ${item.name}`} onClick={() => onRemove(item)}>
                      <TrashBinMinimalisticIcon aria-hidden />
                    </IconButton>
                  </div>
                </TableCell>
              ) : null}
            </TableRow>
          ))}
        </TableBody>
      </Table>
    </div>
  );
}

function PayStructureDialogs({
  structure,
  dialog,
  onClose,
}: {
  structure: PayStructureResponse;
  dialog: DialogState;
  onClose: () => void;
}) {
  const invalidate = useInvalidatePayStructures();
  const remove = useRemoveComponentAssignment({ mutation: { onSuccess: invalidate } });

  switch (dialog.kind) {
    case "editBase":
      return <EditPayStructureDialog structure={structure} onClose={onClose} />;
    case "add":
      return (
        <AddComponentAssignmentDialog
          employeeId={structure.employee.id}
          assignedComponentIds={structure.components.map((c) => c.salaryComponentId)}
          onClose={onClose}
        />
      );
    case "editAssignment":
      return (
        <EditComponentAssignmentDialog
          employeeId={structure.employee.id}
          assignment={dialog.assignment}
          onClose={onClose}
        />
      );
    case "removeAssignment":
      return (
        <ConfirmDialog
          open
          onOpenChange={(open) => (open ? undefined : onClose())}
          title={`Remove ${dialog.assignment.name}?`}
          description="This component is removed from the current pay structure. No past figures are kept."
          confirmLabel="Remove component"
          destructive
          pending={remove.isPending}
          onConfirm={async () => {
            await remove.mutateAsync({
              employeeId: structure.employee.id,
              id: dialog.assignment.id,
            });
            notify.success("Salary component removed.");
          }}
        />
      );
    case "none":
    default:
      return null;
  }
}

/**
 * Displays a person's basic salary, payment method and assigned salary components (COMP-10 to
 * COMP-13). Edit actions show only when `structure.can.edit` is true (never on one's own record).
 */
export function PayStructureView({ structure }: { structure: PayStructureResponse }) {
  const [dialog, setDialog] = useState<DialogState>({ kind: "none" });
  const canEdit = structure.can.edit;
  const rows = [
    { label: "Monthly basic salary", value: <Money amount={structure.basicSalary} /> },
    { label: "Payment method", value: paymentMethodLabels[structure.paymentMethod] },
  ];

  return (
    <div className="flex flex-col gap-4">
      <SectionCard
        title="Base pay"
        description={canEdit ? "Changes apply from now; no past figures are kept." : undefined}
        action={
          canEdit ? (
            <Button variant="outline" onClick={() => setDialog({ kind: "editBase" })}>
              <PenIcon aria-hidden />
              Edit base pay
            </Button>
          ) : null
        }
      >
        <DetailList rows={rows} />
      </SectionCard>

      <SectionCard
        title="Salary components"
        description="Earnings, deductions and benefits attached to this pay structure."
        action={
          canEdit ? (
            <Button onClick={() => setDialog({ kind: "add" })}>
              <AddIcon aria-hidden />
              Add component
            </Button>
          ) : null
        }
      >
        {structure.components.length === 0 ? (
          <EmptyState
            icon={WalletMoneyIcon}
            title="No salary components assigned."
            action={
              canEdit ? (
                <Button variant="outline" onClick={() => setDialog({ kind: "add" })}>
                  <AddCircleIcon aria-hidden />
                  Add component
                </Button>
              ) : undefined
            }
          />
        ) : (
          <ComponentsTable
            components={structure.components}
            canEdit={canEdit}
            onEdit={(assignment) => setDialog({ kind: "editAssignment", assignment })}
            onRemove={(assignment) => setDialog({ kind: "removeAssignment", assignment })}
          />
        )}
      </SectionCard>

      <PayStructureDialogs
        structure={structure}
        dialog={dialog}
        onClose={() => setDialog({ kind: "none" })}
      />
    </div>
  );
}
