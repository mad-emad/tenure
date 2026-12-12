"use client";
import { useState } from "react";
import { SamplePicker } from "@/components/shared/sample-picker";
import { FieldFrame } from "@/components/shared/field-frame";
import { Input } from "@/components/ui/input";
import { fileProblem, acceptedTypes } from "@/components/shared/file-rules";
import { useSession } from "@/lib/session/session-provider";

type Source = { file: File } | { sampleKey: string };
export function useFileChoice() {
  const [data, setData] = useState<Source | null>(null);
  const [error, setError] = useState<string | null>(null);
  function select(next: Source | null) {
    const problem = next && "file" in next ? fileProblem(next.file, "document") : null;
    setData(problem ? null : next);
    setError(problem);
  }
  function valid(required: boolean) {
    if (data) return true;
    if (error) return false;
    if (required) setError("Choose a file.");
    return !required;
  }
  return { data, error, select, valid };
}
export function FileChoice({
  choice,
  samples,
  required,
}: {
  choice: ReturnType<typeof useFileChoice>;
  samples: { key: string; label: string }[];
  required: boolean;
}) {
  const { organization } = useSession();
  if (organization.isDemo)
    return (
      <div className="grid gap-2">
        <SamplePicker samples={samples} onPick={(sampleKey) => choice.select({ sampleKey })} />
        {choice.data && "sampleKey" in choice.data ? (
          <output className="text-sm">Chosen file · {choice.data.sampleKey.slice(7)}</output>
        ) : null}
        {choice.error ? (
          <p role="alert" className="text-sm text-danger-foreground">
            {choice.error}
          </p>
        ) : null}
      </div>
    );
  return (
    <FieldFrame
      label="File"
      required={required}
      error={choice.error ?? undefined}
      hint="PDF, PNG, JPEG or WebP up to 5 MB."
    >
      {(props) => (
        <Input
          {...props}
          type="file"
          accept={acceptedTypes("document").join(",")}
          onChange={(event) => {
            const file = event.target.files?.[0];
            choice.select(file ? { file } : null);
          }}
        />
      )}
    </FieldFrame>
  );
}
