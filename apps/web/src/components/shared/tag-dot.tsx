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
