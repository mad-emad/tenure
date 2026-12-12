import {
  AwardIcon,
  CompassIcon,
  FlameIcon,
  HandIcon,
  HeartHandshakeIcon,
  type LucideIcon,
  RocketIcon,
  SparklesIcon,
  StarIcon,
  TrophyIcon,
} from "lucide-react";
import { PraiseBadge } from "@/lib/api/generated/model";
import { praiseBadgeLabel } from "@/lib/praise-badges";

export type BadgeMeta = { label: string; icon: LucideIcon };

/** All nine praise badges with their labels (`lib/praise-badges.ts`) and icons. */
export const praiseBadges: Record<PraiseBadge, BadgeMeta> = {
  [PraiseBadge.topPerformer]: {
    label: praiseBadgeLabel(PraiseBadge.topPerformer),
    icon: TrophyIcon,
  },
  [PraiseBadge.leadershipImpact]: {
    label: praiseBadgeLabel(PraiseBadge.leadershipImpact),
    icon: CompassIcon,
  },
  [PraiseBadge.customerHero]: {
    label: praiseBadgeLabel(PraiseBadge.customerHero),
    icon: AwardIcon,
  },
  [PraiseBadge.aboveAndBeyond]: {
    label: praiseBadgeLabel(PraiseBadge.aboveAndBeyond),
    icon: RocketIcon,
  },
  [PraiseBadge.highFive]: { label: praiseBadgeLabel(PraiseBadge.highFive), icon: HandIcon },
  [PraiseBadge.leavingALegacy]: {
    label: praiseBadgeLabel(PraiseBadge.leavingALegacy),
    icon: FlameIcon,
  },
  [PraiseBadge.teamPlayer]: {
    label: praiseBadgeLabel(PraiseBadge.teamPlayer),
    icon: HeartHandshakeIcon,
  },
  [PraiseBadge.rockstarRookie]: {
    label: praiseBadgeLabel(PraiseBadge.rockstarRookie),
    icon: SparklesIcon,
  },
  [PraiseBadge.risingStar]: { label: praiseBadgeLabel(PraiseBadge.risingStar), icon: StarIcon },
};

export const praiseBadgeOptions = Object.values(PraiseBadge).map((value) => ({
  value,
  label: praiseBadges[value].label,
}));
