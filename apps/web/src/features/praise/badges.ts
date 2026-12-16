import { CompassIcon } from "@solar-icons/react/linear/compass";
import { CupStarIcon } from "@solar-icons/react/linear/cup-star";
import { FireIcon } from "@solar-icons/react/linear/fire";
import { HandHeartIcon } from "@solar-icons/react/linear/hand-heart";
import { HandIcon } from "@solar-icons/react/linear/hand";
import { MedalRibbonIcon } from "@solar-icons/react/linear/medal-ribbon";
import { RocketIcon } from "@solar-icons/react/linear/rocket";
import { StarIcon } from "@solar-icons/react/linear/star";
import { StarsIcon } from "@solar-icons/react/linear/stars";
import type { Icon as SolarIcon } from "@solar-icons/react/lib/types";
import type { TagColor } from "@/components/shared/tag-dot";
import { PraiseBadge } from "@/lib/api/generated/model";
import { praiseBadgeLabel } from "@/lib/praise-badges";

/** A badge as it is drawn: its PRS-02 label, its icon, and the tag colour of its medal. */
export type BadgeMeta = { label: string; icon: SolarIcon; color: TagColor };

/** All nine praise badges with their labels (`lib/praise-badges.ts`) and icons. */
export const praiseBadges: Record<PraiseBadge, BadgeMeta> = {
  [PraiseBadge.topPerformer]: {
    label: praiseBadgeLabel(PraiseBadge.topPerformer),
    icon: CupStarIcon,
    color: "amber",
  },
  [PraiseBadge.leadershipImpact]: {
    label: praiseBadgeLabel(PraiseBadge.leadershipImpact),
    icon: CompassIcon,
    color: "blue",
  },
  [PraiseBadge.customerHero]: {
    label: praiseBadgeLabel(PraiseBadge.customerHero),
    icon: MedalRibbonIcon,
    color: "emerald",
  },
  [PraiseBadge.aboveAndBeyond]: {
    label: praiseBadgeLabel(PraiseBadge.aboveAndBeyond),
    icon: RocketIcon,
    color: "violet",
  },
  [PraiseBadge.highFive]: {
    label: praiseBadgeLabel(PraiseBadge.highFive),
    icon: HandIcon,
    color: "orange",
  },
  [PraiseBadge.leavingALegacy]: {
    label: praiseBadgeLabel(PraiseBadge.leavingALegacy),
    icon: FireIcon,
    color: "red",
  },
  [PraiseBadge.teamPlayer]: {
    label: praiseBadgeLabel(PraiseBadge.teamPlayer),
    icon: HandHeartIcon,
    color: "pink",
  },
  [PraiseBadge.rockstarRookie]: {
    label: praiseBadgeLabel(PraiseBadge.rockstarRookie),
    icon: StarsIcon,
    color: "cyan",
  },
  [PraiseBadge.risingStar]: {
    label: praiseBadgeLabel(PraiseBadge.risingStar),
    icon: StarIcon,
    color: "amber",
  },
};

export const praiseBadgeOptions = Object.values(PraiseBadge).map((value) => ({
  value,
  label: praiseBadges[value].label,
}));
