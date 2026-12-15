"use client";

import { FileIcon } from "@solar-icons/react/linear/file";
import { Button } from "@/components/ui/button";

type SampleOption = { key: string; label: string };

export type SamplePickerProps = {
  /** The built-in samples suitable for this field, by key (`sample/…`, DEMO-44). */
  samples: SampleOption[];
  /** What the sample is for: "A demo organization imports …". */
  description?: string;
  onPick: (key: string) => void;
  pending?: boolean;
};

// "Choose a sample file" (09-demo.md DEMO-43): where a demo organization would upload, it picks a
// built-in sample instead. Presentational: the owning feature sends the key to its endpoint.
export function SamplePicker({ samples, description, onPick, pending = false }: SamplePickerProps) {
  return (
    <fieldset className="flex flex-col gap-2">
      <legend className="mb-2 text-sm font-medium">Choose a sample file</legend>
      {description === undefined ? null : (
        <p className="text-sm text-muted-foreground">{description}</p>
      )}
      <div className="flex flex-wrap gap-2">
        {samples.map((sample) => (
          <Button
            key={sample.key}
            type="button"
            variant="outline"
            disabled={pending}
            onClick={() => onPick(sample.key)}
          >
            <FileIcon aria-hidden />
            {sample.label}
          </Button>
        ))}
      </div>
    </fieldset>
  );
}
