"use client";
import { TrashBinTrashIcon } from "@solar-icons/react/linear/trash-bin-trash";
import { MapArrowRightIcon } from "@solar-icons/react/linear/map-arrow-right";
import { PenIcon } from "@solar-icons/react/linear/pen";
import { DocumentAddIcon } from "@solar-icons/react/linear/document-add";
import { ClipboardCheckIcon } from "@solar-icons/react/linear/clipboard-check";
import { useState } from "react";
import { Card } from "@/components/ui/card";
import { Button } from "@/components/ui/button";
import { ConfirmDialog } from "@/components/shared/confirm-dialog";
import { RecordAttachments } from "@/components/shared/record-attachments";
import { DateText, Money } from "@/components/shared/format";
import { CardSkeleton } from "@/components/shared/skeletons";
import { ErrorState } from "@/components/shared/error-state";
import {
  useAddJobOfferDocument,
  useDeleteJobOfferDocument,
  useGetJobOfferPay,
  useDeleteJobOffer,
  useReleaseJobOffer,
} from "@/lib/api/generated/hiring/hiring";
import type { CandidateDetailResponse, JobOfferResponse } from "@/lib/api/generated/model";
import { ApiError, refreshOnStateChanged } from "@/lib/api/problem";
import { useInvalidateHiring } from "../hooks/use-invalidate-hiring";
import { label } from "../schemas";
import { AnswerForm, PayForm, OfferForm } from "./offer-form";

type Props = { offer: JobOfferResponse };

// Runs a change to the offer and reloads the candidate after it, and also after 409
// `state_changed` (hired or answered meanwhile, X-43); the error is rethrown for the dialog.
function useOfferChange(offer: JobOfferResponse) {
  const refresh = useInvalidateHiring(offer.candidateId, offer.id);
  return async (change: () => Promise<unknown>) => {
    try {
      await change();
    } catch (error) {
      refreshOnStateChanged(error, refresh);
      throw error;
    }
    await refresh();
  };
}

/**
 * The messages of a refused release (HIRE-23 names `validUntil` or `joiningDate`), so the dialog
 * says which date stops it rather than only "One or more fields are invalid.".
 */
export function releaseRefusal(error: unknown): string | undefined {
  if (!(error instanceof ApiError) || error.status !== 400 || error.errors === undefined) {
    return undefined;
  }
  const messages = Object.values(error.errors).flat();
  return messages.length === 0 ? undefined : messages.join(" ");
}
export function OfferPay({ offer }: { offer: JobOfferResponse }) {
  const query = useGetJobOfferPay(offer.id, { query: { enabled: offer.can.viewPay } });
  const [editing, setEditing] = useState(false);
  if (!offer.can.viewPay) return null;
  if (query.isPending) return <CardSkeleton />;
  if (query.isError)
    return <ErrorState variant="inline" error={query.error} onRetry={() => void query.refetch()} />;
  const pay = query.data;
  return (
    <div className="flex flex-wrap items-center gap-3">
      <span>
        Monthly basic salary ·{" "}
        {pay.basicSalary === null ? "Not specified" : <Money amount={pay.basicSalary} />} ·{" "}
        {label(pay.paymentMethod)}
      </span>
      {pay.canEdit ? (
        <Button variant="outline" onClick={() => setEditing(true)}>
          <PenIcon aria-hidden />
          Edit pay
        </Button>
      ) : null}
      {editing ? (
        <PayForm pay={pay} candidateId={offer.candidateId} close={() => setEditing(false)} />
      ) : null}
    </div>
  );
}
function Documents({ offer }: Props) {
  const add = useAddJobOfferDocument(),
    remove = useDeleteJobOfferDocument();
  const { id } = offer;
  const run = useOfferChange(offer);
  return (
    <RecordAttachments
      files={offer.documents}
      editable={offer.can.manageDocuments}
      limit={5}
      samples={[
        { key: "sample/contract.pdf", label: "Contract" },
        { key: "sample/offer-letter.pdf", label: "Offer letter" },
      ]}
      pending={add.isPending}
      upload={(data) => run(() => add.mutateAsync({ id, data }))}
      detach={(documentId) => run(() => remove.mutateAsync({ id, documentId }))}
    />
  );
}
// Delete or release, confirmed; a refused release says which date stopped it (HIRE-23).
function OfferConfirm({
  offer,
  candidateName,
  deleting,
  close,
}: Props & { candidateName: string; deleting: boolean; close: () => void }) {
  const [refusal, setRefusal] = useState<string>();
  const refresh = useInvalidateHiring(offer.candidateId, offer.id);
  const run = useOfferChange(offer);
  const remove = useDeleteJobOffer(),
    release = useReleaseJobOffer();
  async function confirm() {
    setRefusal(undefined);
    try {
      await run(() => (deleting ? remove : release).mutateAsync({ id: offer.id }));
    } catch (error) {
      const message = deleting ? undefined : releaseRefusal(error);
      if (message !== undefined) {
        // A date rule refused it (the day turned since the page loaded): show which, and reload
        // so the offer shows Edit instead of Release.
        setRefusal(message);
        void refresh();
      }
      throw error;
    }
  }
  return (
    <ConfirmDialog
      open
      onOpenChange={(open) => {
        if (!open) close();
      }}
      title={`${deleting ? "Delete" : "Release"} the offer to ${candidateName}?`}
      description={
        deleting
          ? "This removes the offer, its answer and all attached files."
          : "The offer will become read-only. Record the candidate’s response when you receive it."
      }
      confirmLabel={deleting ? "Delete offer" : "Release offer"}
      destructive={deleting}
      error={refusal}
      onConfirm={confirm}
    />
  );
}
function Actions({
  offer,
  candidateName,
  edit,
}: Props & { candidateName: string; edit: () => void }) {
  const [dialog, setDialog] = useState<"delete" | "release" | "answer" | null>(null);
  const close = () => setDialog(null);
  const { can } = offer;
  return (
    <div className="flex flex-wrap gap-2">
      {can.edit ? (
        <Button variant="outline" onClick={edit}>
          <PenIcon aria-hidden />
          Edit offer
        </Button>
      ) : null}
      {can.release ? (
        <Button onClick={() => setDialog("release")}>
          <MapArrowRightIcon aria-hidden className="rtl:rotate-180" />
          Release offer
        </Button>
      ) : null}
      {offer.status === "draft" && can.edit && !can.release ? (
        <p className="basis-full text-sm text-muted-foreground">
          To release this offer, its validity date must be today or later and the joining date on or
          after it. Edit the offer to change them.
        </p>
      ) : null}
      {can.recordAnswer ? (
        <Button onClick={() => setDialog("answer")}>
          <ClipboardCheckIcon aria-hidden />
          Record response
        </Button>
      ) : null}
      {can.delete ? (
        <Button variant="ghost" onClick={() => setDialog("delete")}>
          <TrashBinTrashIcon aria-hidden />
          Delete offer
        </Button>
      ) : null}
      {dialog === "answer" ? <AnswerForm offer={offer} close={close} /> : null}
      {dialog === "delete" || dialog === "release" ? (
        <OfferConfirm
          offer={offer}
          candidateName={candidateName}
          deleting={dialog === "delete"}
          close={close}
        />
      ) : null}
    </div>
  );
}
export function Offer({ candidate }: { candidate: CandidateDetailResponse }) {
  const [editing, setEditing] = useState(false);
  const { offer } = candidate;
  return (
    <Card className="wrap-anywhere">
      <h2 className="font-semibold">Job offer</h2>
      {offer ? (
        <>
          <p>
            {offer.isExpired
              ? "Expired"
              : offer.status === "rejected"
                ? "Declined"
                : label(offer.status)}{" "}
            · {offer.jobTitle} · {offer.company.name} {offer.department?.name}
          </p>
          <p>
            {label(offer.workType)} · {label(offer.timeType)}
          </p>
          <p>
            Valid until <DateText value={offer.validUntil} /> · Joining{" "}
            <DateText value={offer.joiningDate} />
          </p>
          {offer.responseNote ? <p>{offer.responseNote}</p> : null}
          {offer.can.viewPay ? <OfferPay offer={offer} /> : null}
          <Documents offer={offer} />
          <Actions offer={offer} candidateName={candidate.name} edit={() => setEditing(true)} />
        </>
      ) : null}
      {candidate.can.createOffer ? (
        <Button className="w-fit" onClick={() => setEditing(true)}>
          <DocumentAddIcon aria-hidden />
          Create offer
        </Button>
      ) : null}
      {editing ? <OfferForm candidate={candidate} close={() => setEditing(false)} /> : null}
    </Card>
  );
}
