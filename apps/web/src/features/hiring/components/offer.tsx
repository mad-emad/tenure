"use client";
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
import { refreshOnStateChanged } from "@/lib/api/problem";
import { useInvalidateHiring } from "../hooks/use-invalidate-hiring";
import { label } from "../schemas";
import { AnswerForm, PayForm, OfferForm } from "./offer-form";

type Props = { offer: JobOfferResponse };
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
  const refresh = useInvalidateHiring(offer.candidateId, id);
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
      upload={async (data) => {
        await add.mutateAsync({ id, data });
        await refresh();
      }}
      detach={async (documentId) => {
        await remove.mutateAsync({ id, documentId });
        await refresh();
      }}
    />
  );
}
function Actions({ offer, edit }: Props & { edit: () => void }) {
  const [dialog, setDialog] = useState<"delete" | "release" | "answer" | null>(null);
  const refresh = useInvalidateHiring(offer.candidateId, offer.id);
  const remove = useDeleteJobOffer(),
    release = useReleaseJobOffer();
  const deleting = dialog === "delete";
  const { can } = offer;
  async function confirm() {
    try {
      await (deleting ? remove : release).mutateAsync({ id: offer.id });
      await refresh();
    } catch (error) {
      refreshOnStateChanged(error, refresh);
      throw error;
    }
  }
  return (
    <div className="flex flex-wrap gap-2">
      {can.edit ? (
        <Button variant="outline" onClick={edit}>
          Edit offer
        </Button>
      ) : null}
      {can.release ? <Button onClick={() => setDialog("release")}>Release offer</Button> : null}
      {can.recordAnswer ? (
        <Button onClick={() => setDialog("answer")}>Record response</Button>
      ) : null}
      {can.delete ? (
        <Button variant="ghost" onClick={() => setDialog("delete")}>
          Delete offer
        </Button>
      ) : null}
      {dialog === "answer" ? <AnswerForm offer={offer} close={() => setDialog(null)} /> : null}
      <ConfirmDialog
        open={deleting || dialog === "release"}
        onOpenChange={(open) => {
          if (!open) setDialog(null);
        }}
        title={deleting ? "Delete this offer?" : "Release this offer?"}
        description={
          deleting
            ? "This removes the offer, its answer and all attached files."
            : "The offer will become read-only. Record the candidate’s response when you receive it."
        }
        confirmLabel={deleting ? "Delete offer" : "Release offer"}
        destructive={deleting}
        onConfirm={confirm}
      />
    </div>
  );
}
export function Offer({ candidate }: { candidate: CandidateDetailResponse }) {
  const [editing, setEditing] = useState(false);
  const { offer } = candidate;
  return (
    <Card className="grid gap-4 p-5 wrap-anywhere">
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
          <Actions offer={offer} edit={() => setEditing(true)} />
        </>
      ) : null}
      {candidate.can.createOffer ? (
        <Button className="w-fit" onClick={() => setEditing(true)}>
          Create offer
        </Button>
      ) : null}
      {editing ? <OfferForm candidate={candidate} close={() => setEditing(false)} /> : null}
    </Card>
  );
}
