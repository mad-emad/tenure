"use client";

import { TrashBinTrashIcon } from "@solar-icons/react/linear/trash-bin-trash";
import { useState } from "react";
import { ConfirmDialog } from "@/components/shared/confirm-dialog";
import { FileUpload } from "@/components/shared/file-upload";
import { notify } from "@/components/shared/notify";
import { SamplePicker } from "@/components/shared/sample-picker";
import { Button } from "@/components/ui/button";
import {
  useAddExpenseReceipt,
  useDeleteExpenseReceipt,
} from "@/lib/api/generated/expenses/expenses";
import type {
  AddExpenseReceiptBody,
  ExpenseItemResponse,
  ExpenseReceiptResponse,
} from "@/lib/api/generated/model";
import { problemMessage, refreshOnStateChanged } from "@/lib/api/problem";
import { useSession } from "@/lib/session/session-provider";
import { useInvalidateExpenses } from "../hooks/use-invalidate-expenses";

const samples = [
  { key: "sample/receipt-flight.pdf", label: "Flight receipt" },
  { key: "sample/receipt-hotel.png", label: "Hotel receipt" },
  { key: "sample/receipt-meal.png", label: "Meal receipt" },
  { key: "sample/receipt-generic.pdf", label: "General receipt" },
];

function ReceiptLinks({
  receipts,
  onRemove,
}: {
  receipts: ExpenseReceiptResponse[];
  onRemove?: (receipt: ExpenseReceiptResponse) => void;
}) {
  return (
    <ul className="grid gap-2">
      {receipts.map((receipt) => (
        <li className="flex flex-wrap items-center gap-2" key={receipt.id}>
          <a className="break-all underline underline-offset-4" href={receipt.url}>
            {receipt.fileName}
          </a>
          {onRemove && (
            <Button
              type="button"
              variant="ghost"
              onClick={() => onRemove(receipt)}
              aria-label={`Remove receipt ${receipt.fileName}`}
            >
              <TrashBinTrashIcon aria-hidden />
              Remove
            </Button>
          )}
        </li>
      ))}
    </ul>
  );
}

export function ExpenseReceipts({
  id,
  item,
  editable,
}: {
  id: string;
  item: ExpenseItemResponse;
  editable: boolean;
}) {
  const { organization } = useSession();
  const invalidate = useInvalidateExpenses();
  const onError = (error: unknown) => refreshOnStateChanged(error, () => invalidate(id));
  const add = useAddExpenseReceipt({ mutation: { onError } });
  const remove = useDeleteExpenseReceipt({ mutation: { onError } });
  const [deleting, setDeleting] = useState<ExpenseReceiptResponse | null>(null);
  const [sampleError, setSampleError] = useState("");

  async function upload(data: AddExpenseReceiptBody) {
    await add.mutateAsync({ id, itemId: item.id, data });
    await invalidate(id);
    notify.success("Receipt attached.");
  }

  async function pick(sampleKey: string) {
    setSampleError("");
    try {
      await upload({ sampleKey });
    } catch (error) {
      setSampleError(problemMessage(error));
    }
  }

  if (!editable && item.receipts.length === 0) return null;

  return (
    <div className="grid gap-2">
      {item.receipts.length > 0 && (
        <ReceiptLinks receipts={item.receipts} onRemove={editable ? setDeleting : undefined} />
      )}
      {editable &&
        (organization.isDemo ? (
          item.receipts.length >= 5 ? (
            <p className="text-sm text-muted-foreground">Five receipts attached.</p>
          ) : (
            <SamplePicker
              samples={samples}
              onPick={(key) => void pick(key)}
              pending={add.isPending}
            />
          )
        ) : (
          <FileUpload
            kind="document"
            label="Upload receipt"
            remaining={item.receipts.length >= 5 ? 0 : 1}
            disabled={add.isPending}
            onUpload={(file) => upload({ file })}
          />
        ))}
      {sampleError && (
        <p role="alert" className="text-sm text-danger-foreground">
          {sampleError}
        </p>
      )}
      {deleting && (
        <ConfirmDialog
          open
          onOpenChange={(open) => (open ? undefined : setDeleting(null))}
          title="Remove this receipt?"
          description="The file will be removed from the expense item."
          confirmLabel="Remove receipt"
          destructive
          pending={remove.isPending}
          onConfirm={async () => {
            await remove.mutateAsync({ id, itemId: item.id, receiptId: deleting.id });
            await invalidate(id);
            notify.success("Receipt removed.");
          }}
        />
      )}
    </div>
  );
}
