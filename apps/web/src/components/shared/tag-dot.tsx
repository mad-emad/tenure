import { cn } from "@/lib/utils";

/** The eight tag colours a person picks (10-interface.md section 2.4); the stored value is the name. */
export const tagColors = [
  "red",
  "orange",
  "amber",
  "emerald",
  "cyan",
  "blue",
  "violet",
  "pink",
] as const;
export type TagColor = (typeof tagColors)[number];

export const tagColorNames: Record<TagColor, string> = {
  red: "Red",
  orange: "Orange",
  amber: "Amber",
  emerald: "Emerald",
  cyan: "Cyan",
  blue: "Blue",
  violet: "Violet",
  pink: "Pink",
};

export const tagBackgrounds: Record<TagColor, string> = {
  red: "bg-tag-red",
  orange: "bg-tag-orange",
  amber: "bg-tag-amber",
  emerald: "bg-tag-emerald",
  cyan: "bg-tag-cyan",
  blue: "bg-tag-blue",
  violet: "bg-tag-violet",
  pink: "bg-tag-pink",
};

/** The colour as the text colour, for a mark drawn with `currentColor` in an SVG. */
export const tagMarks: Record<TagColor, string> = {
  red: "text-tag-red",
  orange: "text-tag-orange",
  amber: "text-tag-amber",
  emerald: "text-tag-emerald",
  cyan: "text-tag-cyan",
  blue: "text-tag-blue",
  violet: "text-tag-violet",
  pink: "text-tag-pink",
};

/** The colour as a tint: the colour itself for an icon, on a tenth of it as the surface behind. */
export const tagTints: Record<TagColor, string> = {
  red: "bg-tag-red/10 text-tag-red",
  orange: "bg-tag-orange/10 text-tag-orange",
  amber: "bg-tag-amber/10 text-tag-amber",
  emerald: "bg-tag-emerald/10 text-tag-emerald",
  cyan: "bg-tag-cyan/10 text-tag-cyan",
  blue: "bg-tag-blue/10 text-tag-blue",
  violet: "bg-tag-violet/10 text-tag-violet",
  pink: "bg-tag-pink/10 text-tag-pink",
};

/**
 * A steady colour for a name that has none stored, such as a department: the same name gets the
 * same colour on every page and every visit.
 */
export function tagColorOf(name: string): TagColor {
  let hash = 0;
  for (const letter of name.trim().toLowerCase()) {
    hash = (hash * 31 + (letter.codePointAt(0) ?? 0)) % 9973;
  }
  return tagColors[hash % tagColors.length] ?? "blue";
}

// The order colours are handed out in when a whole set of names is known: neighbours in the list
// are far apart on the wheel, so two names next to each other never look alike.
const spread: TagColor[] = ["blue", "emerald", "violet", "amber", "pink", "cyan", "red", "orange"];

/**
 * One colour per name of a known set, such as the departments of an organization: the names in
 * alphabetical order take the colours in turn, so no two share one until all eight are in use.
 */
export function tagColorsFor(names: readonly string[]): Map<string, TagColor> {
  const sorted = [...new Set(names.map((name) => name.trim()))].toSorted((a, b) =>
    a.localeCompare(b),
  );
  return new Map(sorted.map((name, index) => [name, spread[index % spread.length] ?? "blue"]));
}

/** The colour as an outline on a fifth of itself: something asked for and not yet decided. */
export const tagOutlines: Record<TagColor, string> = {
  red: "border-tag-red bg-tag-red/20",
  orange: "border-tag-orange bg-tag-orange/20",
  amber: "border-tag-amber bg-tag-amber/20",
  emerald: "border-tag-emerald bg-tag-emerald/20",
  cyan: "border-tag-cyan bg-tag-cyan/20",
  blue: "border-tag-blue bg-tag-blue/20",
  violet: "border-tag-violet bg-tag-violet/20",
  pink: "border-tag-pink bg-tag-pink/20",
};

// The colour mark of a shift, policy, category or asset type (UI-07): an 8 px dot, or a 3 px bar
// at the start edge of a row or calendar cell. Decorative: the name is always written beside it.
export function TagDot({
  color,
  variant = "dot",
  className,
}: {
  color: TagColor;
  variant?: "dot" | "bar";
  className?: string;
}) {
  return (
    <span
      aria-hidden
      data-slot="tag-dot"
      className={cn(
        "shrink-0",
        variant === "dot"
          ? "inline-block size-2 rounded-full"
          : "absolute inset-y-0 start-0 w-[3px]",
        tagBackgrounds[color],
        className,
      )}
    />
  );
}
