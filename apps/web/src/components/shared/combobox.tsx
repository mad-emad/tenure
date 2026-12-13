"use client";

import { CaretUpDownIcon } from "@phosphor-icons/react/dist/ssr/CaretUpDown";
import { CheckIcon } from "@phosphor-icons/react/dist/ssr/Check";
import { type ReactNode, useState } from "react";
import { Badge } from "@/components/ui/badge";
import {
  Command,
  CommandEmpty,
  CommandGroup,
  CommandInput,
  CommandItem,
  CommandList,
  CommandLoading,
} from "@/components/ui/command";
import { controlClasses } from "@/components/ui/input";
import { Popover, PopoverContent, PopoverTrigger } from "@/components/ui/popover";
import { cn } from "@/lib/utils";
import type { FieldControlProps } from "./field-frame";

export type ComboboxOption = { value: string; label: string; description?: string };

type PickerBase = Partial<FieldControlProps> & {
  options: ComboboxOption[];
  placeholder?: string;
  searchPlaceholder?: string;
  emptyText?: string;
  disabled?: boolean;
  /** Server-side search: the list is not filtered locally and each change of the query is reported. */
  onSearch?: (query: string) => void;
  loading?: boolean;
  renderOption?: (option: ComboboxOption) => ReactNode;
};

// One searchable list inside a popover, built on the command primitive (A11Y-18).
function PickerList({
  options,
  selected,
  onPick,
  searchPlaceholder = "Search",
  emptyText = "Nothing found.",
  onSearch,
  loading = false,
  renderOption,
}: Omit<PickerBase, keyof FieldControlProps | "placeholder" | "disabled"> & {
  selected: (value: string) => boolean;
  onPick: (value: string) => void;
}) {
  return (
    <Command shouldFilter={onSearch === undefined}>
      <CommandInput placeholder={searchPlaceholder} onValueChange={onSearch} />
      <CommandList>
        {loading ? (
          <CommandLoading>Searching</CommandLoading>
        ) : (
          <CommandEmpty>{emptyText}</CommandEmpty>
        )}
        <CommandGroup>
          {options.map((option) => (
            <CommandItem
              key={option.value}
              value={`${option.label} ${option.value}`}
              onSelect={() => onPick(option.value)}
            >
              <CheckIcon
                aria-hidden
                className={cn(selected(option.value) ? "opacity-100" : "opacity-0")}
              />
              {renderOption === undefined ? (
                <span className="flex min-w-0 flex-col">
                  <span className="truncate">{option.label}</span>
                  {option.description === undefined ? null : (
                    <span className="truncate text-xs text-muted-foreground">
                      {option.description}
                    </span>
                  )}
                </span>
              ) : (
                renderOption(option)
              )}
            </CommandItem>
          ))}
        </CommandGroup>
      </CommandList>
    </Command>
  );
}

const triggerClasses = cn(
  controlClasses,
  "flex min-h-10 items-center justify-between gap-2 py-1.5 text-start",
);

export function Combobox({
  value,
  onChange,
  placeholder = "Select",
  disabled,
  ...rest
}: PickerBase & { value: string | null; onChange: (value: string | null) => void }) {
  const [open, setOpen] = useState(false);
  const { options, searchPlaceholder, emptyText, onSearch, loading, renderOption, ...control } =
    rest;
  const current = options.find((option) => option.value === value);
  return (
    <Popover open={open} onOpenChange={setOpen}>
      <PopoverTrigger asChild>
        <button
          type="button"
          aria-haspopup="listbox"
          aria-expanded={open}
          disabled={disabled}
          className={triggerClasses}
          {...control}
        >
          <span className={cn("truncate", current === undefined && "text-muted-foreground")}>
            {current?.label ?? placeholder}
          </span>
          <CaretUpDownIcon aria-hidden className="size-4 shrink-0 opacity-60" />
        </button>
      </PopoverTrigger>
      <PopoverContent className="w-(--radix-popover-trigger-width) min-w-64 p-0">
        <PickerList
          {...{ options, searchPlaceholder, emptyText, onSearch, loading, renderOption }}
          selected={(candidate) => candidate === value}
          onPick={(picked) => {
            onChange(picked === value ? null : picked);
            setOpen(false);
          }}
        />
      </PopoverContent>
    </Popover>
  );
}

export function MultiSelect({
  value,
  onChange,
  placeholder = "Select",
  disabled,
  ...rest
}: PickerBase & { value: string[]; onChange: (value: string[]) => void }) {
  const [open, setOpen] = useState(false);
  const { options, searchPlaceholder, emptyText, onSearch, loading, renderOption, ...control } =
    rest;
  const labels = new Map(options.map((option) => [option.value, option.label]));
  const toggle = (picked: string) =>
    onChange(value.includes(picked) ? value.filter((item) => item !== picked) : [...value, picked]);
  return (
    <Popover open={open} onOpenChange={setOpen}>
      <PopoverTrigger asChild>
        <button
          type="button"
          aria-haspopup="listbox"
          aria-expanded={open}
          disabled={disabled}
          className={triggerClasses}
          {...control}
        >
          <span className="flex min-w-0 flex-wrap gap-1">
            {value.length === 0 ? (
              <span className="text-muted-foreground">{placeholder}</span>
            ) : null}
            {value.map((item) => (
              <Badge key={item} variant="secondary">
                {labels.get(item) ?? item}
              </Badge>
            ))}
          </span>
          <CaretUpDownIcon aria-hidden className="size-4 shrink-0 opacity-60" />
        </button>
      </PopoverTrigger>
      <PopoverContent className="w-(--radix-popover-trigger-width) min-w-64 p-0">
        <PickerList
          {...{ options, searchPlaceholder, emptyText, onSearch, loading, renderOption }}
          selected={(candidate) => value.includes(candidate)}
          onPick={toggle}
        />
      </PopoverContent>
    </Popover>
  );
}
