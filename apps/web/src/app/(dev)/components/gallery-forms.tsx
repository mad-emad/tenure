"use client";

import { SquareTopDownIcon } from "@solar-icons/react/linear/square-top-down";
import { ChecklistMinimalisticIcon } from "@solar-icons/react/linear/checklist-minimalistic";
import { zodResolver } from "@hookform/resolvers/zod";
import { useState } from "react";
import { useForm } from "react-hook-form";
import { z } from "zod";
import { ConfirmDialog } from "@/components/shared/confirm-dialog";
import { DateField, DateRangeField, DateTimeField } from "@/components/shared/date-fields";
import { Field } from "@/components/shared/field";
import { FileList, FileUpload } from "@/components/shared/file-upload";
import { FormDialog } from "@/components/shared/form-dialog";
import { TimeField } from "@/components/shared/time-field";
import { MentionInput } from "@/components/shared/mention-input";
import { PersonPicker, type PersonOption } from "@/components/shared/person-picker";
import { TagColorField } from "@/components/shared/tag-color-field";
import type { TagColor } from "@/components/shared/tag-dot";
import { Button } from "@/components/ui/button";
import { galleryNames, galleryPeople } from "./gallery-data";
import { GallerySection } from "./gallery-section";

const schema = z.object({
  name: z.string().trim().min(1, "Enter a name."),
  notes: z.string(),
  days: z.number().nullable(),
  kind: z.string(),
  remote: z.boolean(),
  notify: z.boolean(),
  shift: z.string(),
  startsOn: z.string().nullable(),
  period: z.object({ start: z.string(), end: z.string() }).nullable(),
  at: z.string().nullable(),
  meetsAt: z.string().nullable(),
});
type Values = z.infer<typeof schema>;

const kinds = [
  { value: "annual", label: "Annual leave" },
  { value: "sick", label: "Sick leave" },
];

function useGalleryForm() {
  return useForm<Values>({
    resolver: zodResolver(schema),
    defaultValues: {
      name: "",
      notes: "",
      days: 1.5,
      kind: "annual",
      remote: true,
      notify: false,
      shift: "day",
      startsOn: "2026-12-07",
      period: null,
      at: "09:00",
      meetsAt: null,
    },
  });
}

function Fields() {
  const form = useGalleryForm();
  const { control } = form;
  return (
    <form
      noValidate
      className="grid gap-4 md:grid-cols-2"
      onSubmit={(event) => void form.handleSubmit(() => undefined)(event)}
    >
      <Field
        variant="text"
        control={control}
        name="name"
        label="Name"
        required
        hint="As it appears on the payslip."
      />
      <Field variant="number" control={control} name="days" label="Days" step={0.5} />
      <Field variant="textarea" control={control} name="notes" label="Notes" />
      <Field variant="select" control={control} name="kind" label="Leave type" options={kinds} />
      <Field
        variant="radio-group"
        control={control}
        name="shift"
        label="Shift"
        options={[
          { value: "day", label: "Day" },
          { value: "night", label: "Night" },
        ]}
      />
      <div className="flex flex-col gap-4">
        <Field variant="checkbox" control={control} name="remote" label="Works remotely" />
        <Field variant="switch" control={control} name="notify" label="Send a notification" />
      </div>
      <DateField control={control} name="startsOn" label="Starts on" />
      <DateRangeField control={control} name="period" label="Period" />
      <TimeField control={control} name="at" label="Time" />
      <DateTimeField control={control} name="meetsAt" label="Meets at" />
      <Button type="submit" className="self-start">
        <ChecklistMinimalisticIcon aria-hidden />
        Check the form
      </Button>
    </form>
  );
}

function Pickers() {
  const [person, setPerson] = useState<PersonOption | null>(null);
  const [color, setColor] = useState<TagColor>("blue");
  const [text, setText] = useState("Thanks @[e2] for the report.");
  return (
    <div className="grid gap-4 md:grid-cols-2">
      <PersonPicker
        aria-label="Person"
        value={person}
        onChange={setPerson}
        people={galleryPeople}
        onSearch={() => undefined}
      />
      <TagColorField aria-label="Colour" value={color} onChange={setColor} />
      <MentionInput
        aria-label="Comment"
        value={text}
        onChange={setText}
        names={galleryNames}
        people={galleryPeople}
        onSearch={() => undefined}
      />
      <div className="flex flex-col gap-2">
        <FileUpload
          kind="document"
          label="Upload a file"
          onUpload={() => new Promise((resolve) => setTimeout(resolve, 800))}
        />
        <FileList
          files={[
            { id: "f1", name: "passport-scan.pdf", contentType: "application/pdf", size: 348_160 },
          ]}
          onRemove={() => undefined}
        />
      </div>
    </div>
  );
}

function Dialogs() {
  const [open, setOpen] = useState<"form" | "typed" | "plain" | null>(null);
  const form = useGalleryForm();
  const close = (next: boolean) => (next ? undefined : setOpen(null));
  return (
    <div className="flex flex-wrap gap-2">
      <Button variant="outline" onClick={() => setOpen("form")}>
        <SquareTopDownIcon aria-hidden />
        Form dialog
      </Button>
      <Button variant="outline" onClick={() => setOpen("typed")}>
        <SquareTopDownIcon aria-hidden />
        Typed confirmation
      </Button>
      <Button variant="outline" onClick={() => setOpen("plain")}>
        <SquareTopDownIcon aria-hidden />
        Plain confirmation
      </Button>
      <FormDialog
        open={open === "form"}
        onOpenChange={close}
        title="Add department"
        form={form}
        submitLabel="Add department"
        onSubmit={() => setOpen(null)}
      >
        <Field variant="text" control={form.control} name="name" label="Name" required />
      </FormDialog>
      <ConfirmDialog
        open={open === "typed"}
        onOpenChange={close}
        title="Delete department Research?"
        description="This cannot be undone."
        confirmLabel="Delete department"
        variant="typed"
        recordName="Research"
        onConfirm={async () => undefined}
      />
      <ConfirmDialog
        open={open === "plain"}
        onOpenChange={close}
        title="Sign out?"
        description="You will need to sign in again."
        confirmLabel="Sign out"
        onConfirm={async () => undefined}
      />
    </div>
  );
}

export function FormsGallery() {
  return (
    <>
      <GallerySection title="Fields">
        <Fields />
      </GallerySection>
      <GallerySection title="Pickers, mentions and files">
        <Pickers />
      </GallerySection>
      <GallerySection title="Dialogs">
        <Dialogs />
      </GallerySection>
    </>
  );
}
