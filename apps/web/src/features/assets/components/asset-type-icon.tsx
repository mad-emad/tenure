import type { Icon } from "@solar-icons/react/lib/types";
import { ArmchairIcon } from "@solar-icons/react/linear/armchair";
import { BoxIcon } from "@solar-icons/react/linear/box";
import { CardIcon } from "@solar-icons/react/linear/card";
import { CpuIcon } from "@solar-icons/react/linear/cpu";
import { HeadphonesRoundIcon } from "@solar-icons/react/linear/headphones-round";
import { KeyIcon } from "@solar-icons/react/linear/key";
import { KeyboardIcon } from "@solar-icons/react/linear/keyboard";
import { LaptopIcon } from "@solar-icons/react/linear/laptop";
import { MonitorIcon } from "@solar-icons/react/linear/monitor";
import { MouseIcon } from "@solar-icons/react/linear/mouse";
import { PrinterIcon } from "@solar-icons/react/linear/printer";
import { ServerIcon } from "@solar-icons/react/linear/server";
import { SmartphoneIcon } from "@solar-icons/react/linear/smartphone";
import { SsdSquareIcon } from "@solar-icons/react/linear/ssd-square";
import { TabletIcon } from "@solar-icons/react/linear/tablet";
import { WheelIcon } from "@solar-icons/react/linear/wheel";
import { WiFiRouterIcon } from "@solar-icons/react/linear/wi-fi-router";
import { WrenchIcon } from "@solar-icons/react/linear/wrench";
import type { assetIcons } from "../labels";

// The icon an Admin chose for an asset type (AST-02), drawn. A name this table does not know,
// such as one added to the API later, falls back to the box.
const icons: Record<(typeof assetIcons)[number], Icon> = {
  laptop: LaptopIcon,
  monitor: MonitorIcon,
  smartphone: SmartphoneIcon,
  tablet: TabletIcon,
  headphones: HeadphonesRoundIcon,
  "hard-drive": SsdSquareIcon,
  keyboard: KeyboardIcon,
  mouse: MouseIcon,
  printer: PrinterIcon,
  server: ServerIcon,
  wifi: WiFiRouterIcon,
  armchair: ArmchairIcon,
  car: WheelIcon,
  key: KeyIcon,
  "credit-card": CardIcon,
  package: BoxIcon,
  wrench: WrenchIcon,
  cpu: CpuIcon,
};

function known(name: string): name is keyof typeof icons {
  return Object.hasOwn(icons, name);
}

export function AssetTypeIcon({ name, className }: { name: string; className?: string }) {
  const Glyph = known(name) ? icons[name] : BoxIcon;
  return <Glyph aria-hidden className={className} />;
}
