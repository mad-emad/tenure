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

export type BadgeMeta = { label: string; icon: LucideIcon };

/** All nine praise badges with their exact labels (02-rules/announcements-and-praise.md PRS-02). */
export const praiseBadges: Record<PraiseBadge, BadgeMeta> = {
  [PraiseBadge.topPerformer]: { label: "Top Performer", icon: TrophyIcon },
  [PraiseBadge.leadershipImpact]: { label: "Leadership Impact", icon: CompassIcon },
  [PraiseBadge.customerHero]: { label: "Customer Hero", icon: AwardIcon },
  [PraiseBadge.aboveAndBeyond]: { label: "Above & Beyond", icon: RocketIcon },
  [PraiseBadge.highFive]: { label: "High Five", icon: HandIcon },
  [PraiseBadge.leavingALegacy]: { label: "Leaving a Legacy", icon: FlameIcon },
  [PraiseBadge.teamPlayer]: { label: "Team Player", icon: HeartHandshakeIcon },
  [PraiseBadge.rockstarRookie]: { label: "Rockstar Rookie", icon: SparklesIcon },
  [PraiseBadge.risingStar]: { label: "Rising Star", icon: StarIcon },
};

export const praiseBadgeOptions = Object.values(PraiseBadge).map((value) => ({
  value,
  label: praiseBadges[value].label,
}));
