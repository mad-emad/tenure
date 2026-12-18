import { tagTints } from "@/components/shared/tag-dot";
import type { PraiseBadge } from "@/lib/api/generated/model";
import { cn } from "@/lib/utils";
import { praiseBadges } from "../badges";

const sizes = {
  24: { disc: "size-6", icon: "size-3.5" },
  32: { disc: "size-8", icon: "size-4" },
  40: { disc: "size-10", icon: "size-5" },
} as const;

/** A praise badge as a small medal: its icon on a disc of its own colour. Decorative. */
export function BadgeMedal({ badge, size = 40 }: { badge: PraiseBadge; size?: 24 | 32 | 40 }) {
  const { icon: Icon, color } = praiseBadges[badge];
  return (
    <span
      aria-hidden
      className={cn(
        "grid shrink-0 place-items-center rounded-full",
        sizes[size].disc,
        tagTints[color],
      )}
    >
      <Icon className={sizes[size].icon} />
    </span>
  );
}
