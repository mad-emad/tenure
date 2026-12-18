import { AvatarFallback, AvatarImage, Avatar as AvatarRoot } from "@/components/ui/avatar";
import { cn } from "@/lib/utils";

export type AvatarSize = 24 | 32 | 40 | 64;

const sizeClasses: Record<AvatarSize, string> = {
  24: "size-6 text-xs",
  32: "size-8 text-xs",
  40: "size-10 text-sm",
  64: "size-16 text-lg",
};

/** Up to two initials of a name: "Maya Lindqvist" gives "ML". */
export function initialsOf(name: string): string {
  const words = name
    .trim()
    .split(/\s+/)
    .filter((word) => word !== "");
  const first = words.at(0)?.at(0) ?? "";
  const last = words.length > 1 ? (words.at(-1)?.at(0) ?? "") : "";
  return `${first}${last}`.toUpperCase();
}

// A person's picture, or their initials on `muted` (10-interface.md section 5). `alt` is the
// name, or empty when the name is written beside it.
export function Avatar({
  name,
  pictureUrl,
  size = 32,
  decorative = false,
  className,
}: {
  name: string;
  pictureUrl: string | null;
  size?: AvatarSize;
  decorative?: boolean;
  className?: string;
}) {
  return (
    <AvatarRoot className={cn(sizeClasses[size], className)}>
      {pictureUrl === null ? null : <AvatarImage src={pictureUrl} alt={decorative ? "" : name} />}
      <AvatarFallback aria-hidden={decorative} aria-label={decorative ? undefined : name}>
        {initialsOf(name)}
      </AvatarFallback>
    </AvatarRoot>
  );
}
