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
import { PraiseBadge } from "@/lib/api/generated/model";
import { praiseBadgeLabel } from "@/lib/praise-badges";

export type BadgeMeta = { label: string; icon: SolarIcon };

/** All nine praise badges with their labels (`lib/praise-badges.ts`) and icons. */
export const praiseBadges: Record<PraiseBadge, BadgeMeta> = {
  [PraiseBadge.topPerformer]: {
    label: praiseBadgeLabel(PraiseBadge.topPerformer),
    icon: CupStarIcon,
  },
  [PraiseBadge.leadershipImpact]: {
    label: praiseBadgeLabel(PraiseBadge.leadershipImpact),
    icon: CompassIcon,
  },
  [PraiseBadge.customerHero]: {
    label: praiseBadgeLabel(PraiseBadge.customerHero),
    icon: MedalRibbonIcon,
  },
  [PraiseBadge.aboveAndBeyond]: {
    label: praiseBadgeLabel(PraiseBadge.aboveAndBeyond),
    icon: RocketIcon,
  },
  [PraiseBadge.highFive]: { label: praiseBadgeLabel(PraiseBadge.highFive), icon: HandIcon },
  [PraiseBadge.leavingALegacy]: {
    label: praiseBadgeLabel(PraiseBadge.leavingALegacy),
    icon: FireIcon,
  },
  [PraiseBadge.teamPlayer]: {
    label: praiseBadgeLabel(PraiseBadge.teamPlayer),
    icon: HandHeartIcon,
  },
  [PraiseBadge.rockstarRookie]: {
    label: praiseBadgeLabel(PraiseBadge.rockstarRookie),
    icon: StarsIcon,
  },
  [PraiseBadge.risingStar]: { label: praiseBadgeLabel(PraiseBadge.risingStar), icon: StarIcon },
};

export const praiseBadgeOptions = Object.values(PraiseBadge).map((value) => ({
  value,
  label: praiseBadges[value].label,
}));
