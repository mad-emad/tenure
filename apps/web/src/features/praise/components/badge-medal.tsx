import { tagTints } from "@/components/shared/tag-dot";
import type { PraiseBadge } from "@/lib/api/generated/model";
import { cn } from "@/lib/utils";
import { praiseBadges } from "../badges";

/** A praise badge as a small medal: its icon on a disc of its own colour. Decorative. */
export function BadgeMedal({ badge, size = 40 }: { badge: PraiseBadge; size?: 32 | 40 }) {
  const { icon: Icon, color } = praiseBadges[badge];
  return (
    <span
      aria-hidden
      className={cn(
        "grid shrink-0 place-items-center rounded-full",
        size === 40 ? "size-10" : "size-8",
        tagTints[color],
      )}
    >
      <Icon className={size === 40 ? "size-5" : "size-4"} />
    </span>
  );
}
