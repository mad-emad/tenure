import type { ComponentType, SVGProps } from "react";
import { HomeAngle2Icon as HomeLinear } from "@solar-icons/react/linear/home-angle-2";
import { HomeAngle2Icon as HomeBold } from "@solar-icons/react/bold/home-angle-2";
import { UserRoundedIcon as UserLinear } from "@solar-icons/react/linear/user-rounded";
import { UserRoundedIcon as UserBold } from "@solar-icons/react/bold/user-rounded";
import { Buildings2Icon as BuildingsLinear } from "@solar-icons/react/linear/buildings-2";
import { Buildings2Icon as BuildingsBold } from "@solar-icons/react/bold/buildings-2";
import { UsersGroupTwoRoundedIcon as TeamLinear } from "@solar-icons/react/linear/users-group-two-rounded";
import { UsersGroupTwoRoundedIcon as TeamBold } from "@solar-icons/react/bold/users-group-two-rounded";
import { Widget2Icon as DashboardLinear } from "@solar-icons/react/linear/widget-2";
import { Widget2Icon as DashboardBold } from "@solar-icons/react/bold/widget-2";
import { UsersGroupRoundedIcon as PeopleLinear } from "@solar-icons/react/linear/users-group-rounded";
import { UsersGroupRoundedIcon as PeopleBold } from "@solar-icons/react/bold/users-group-rounded";
import { CalendarMarkIcon as TimeLinear } from "@solar-icons/react/linear/calendar-mark";
import { CalendarMarkIcon as TimeBold } from "@solar-icons/react/bold/calendar-mark";
import { WalletMoneyIcon as MoneyLinear } from "@solar-icons/react/linear/wallet-money";
import { WalletMoneyIcon as MoneyBold } from "@solar-icons/react/bold/wallet-money";
import { FolderIcon as RecordsLinear } from "@solar-icons/react/linear/folder";
import { FolderIcon as RecordsBold } from "@solar-icons/react/bold/folder";
import { HistoryIcon as AuditLinear } from "@solar-icons/react/linear/history";
import { HistoryIcon as AuditBold } from "@solar-icons/react/bold/history";
import { SettingsIcon as SettingsLinear } from "@solar-icons/react/linear/settings";
import { SettingsIcon as SettingsBold } from "@solar-icons/react/bold/settings";
import { ClockCircleIcon as ClockLinear } from "@solar-icons/react/linear/clock-circle";
import { ClockCircleIcon as ClockBold } from "@solar-icons/react/bold/clock-circle";
import { CalendarIcon as CalendarLinear } from "@solar-icons/react/linear/calendar";
import { CalendarIcon as CalendarBold } from "@solar-icons/react/bold/calendar";
import { BillListIcon as BillLinear } from "@solar-icons/react/linear/bill-list";
import { BillListIcon as BillBold } from "@solar-icons/react/bold/bill-list";
import { HandMoneyIcon as HandMoneyLinear } from "@solar-icons/react/linear/hand-money";
import { HandMoneyIcon as HandMoneyBold } from "@solar-icons/react/bold/hand-money";
import { WalletIcon as WalletLinear } from "@solar-icons/react/linear/wallet";
import { WalletIcon as WalletBold } from "@solar-icons/react/bold/wallet";
import { LaptopMinimalisticIcon as LaptopLinear } from "@solar-icons/react/linear/laptop-minimalistic";
import { LaptopMinimalisticIcon as LaptopBold } from "@solar-icons/react/bold/laptop-minimalistic";
import { DocumentTextIcon as DocumentLinear } from "@solar-icons/react/linear/document-text";
import { DocumentTextIcon as DocumentBold } from "@solar-icons/react/bold/document-text";
import { ChatRoundDotsIcon as ChatLinear } from "@solar-icons/react/linear/chat-round-dots";
import { ChatRoundDotsIcon as ChatBold } from "@solar-icons/react/bold/chat-round-dots";
import { MegaphoneIcon as MegaphoneLinear } from "@solar-icons/react/linear/megaphone";
import { MegaphoneIcon as MegaphoneBold } from "@solar-icons/react/bold/megaphone";
import { StarsIcon as StarsLinear } from "@solar-icons/react/linear/stars";
import { StarsIcon as StarsBold } from "@solar-icons/react/bold/stars";
import { UserIdIcon as UserIdLinear } from "@solar-icons/react/linear/user-id";
import { UserIdIcon as UserIdBold } from "@solar-icons/react/bold/user-id";
import { StructureIcon as StructureLinear } from "@solar-icons/react/linear/structure";
import { StructureIcon as StructureBold } from "@solar-icons/react/bold/structure";
import { InfoCircleIcon as InfoLinear } from "@solar-icons/react/linear/info-circle";
import { InfoCircleIcon as InfoBold } from "@solar-icons/react/bold/info-circle";
import { ChecklistIcon as ChecklistLinear } from "@solar-icons/react/linear/checklist";
import { ChecklistIcon as ChecklistBold } from "@solar-icons/react/bold/checklist";
import { CalendarDateIcon as CalendarDateLinear } from "@solar-icons/react/linear/calendar-date";
import { CalendarDateIcon as CalendarDateBold } from "@solar-icons/react/bold/calendar-date";
import { CalendarCheckIcon as CalendarCheckLinear } from "@solar-icons/react/linear/calendar-check";
import { CalendarCheckIcon as CalendarCheckBold } from "@solar-icons/react/bold/calendar-check";
import { BuildingsIcon as CompanyLinear } from "@solar-icons/react/linear/buildings";
import { BuildingsIcon as CompanyBold } from "@solar-icons/react/bold/buildings";
import { CaseRoundIcon as CaseLinear } from "@solar-icons/react/linear/case-round";
import { CaseRoundIcon as CaseBold } from "@solar-icons/react/bold/case-round";
import { Sun2Icon as SunLinear } from "@solar-icons/react/linear/sun-2";
import { Sun2Icon as SunBold } from "@solar-icons/react/bold/sun-2";
import { DollarIcon as DollarLinear } from "@solar-icons/react/linear/dollar";
import { DollarIcon as DollarBold } from "@solar-icons/react/bold/dollar";
import { UserPlusRoundedIcon as UserPlusLinear } from "@solar-icons/react/linear/user-plus-rounded";
import { UserPlusRoundedIcon as UserPlusBold } from "@solar-icons/react/bold/user-plus-rounded";
import { Logout2Icon as LogoutLinear } from "@solar-icons/react/linear/logout-2";
import { Logout2Icon as LogoutBold } from "@solar-icons/react/bold/logout-2";
import { MagnifierIcon as SearchLinear } from "@solar-icons/react/linear/magnifier";
import { MagnifierIcon as SearchBold } from "@solar-icons/react/bold/magnifier";
import { BellIcon as BellLinear } from "@solar-icons/react/linear/bell";
import { BellIcon as BellBold } from "@solar-icons/react/bold/bell";

// The Solar icons of the navigation and the shell (linear and bold, solar-icons.dev).

/** A Solar icon in its two weights: linear at rest, bold when its entry is the current page. */
export type NavIcon = {
  linear: ComponentType<SVGProps<SVGSVGElement>>;
  bold: ComponentType<SVGProps<SVGSVGElement>>;
};

export const icon = {
  home: { linear: HomeLinear, bold: HomeBold },
  user: { linear: UserLinear, bold: UserBold },
  buildings: { linear: BuildingsLinear, bold: BuildingsBold },
  team: { linear: TeamLinear, bold: TeamBold },
  dashboard: { linear: DashboardLinear, bold: DashboardBold },
  people: { linear: PeopleLinear, bold: PeopleBold },
  time: { linear: TimeLinear, bold: TimeBold },
  money: { linear: MoneyLinear, bold: MoneyBold },
  records: { linear: RecordsLinear, bold: RecordsBold },
  audit: { linear: AuditLinear, bold: AuditBold },
  settings: { linear: SettingsLinear, bold: SettingsBold },
  clock: { linear: ClockLinear, bold: ClockBold },
  calendar: { linear: CalendarLinear, bold: CalendarBold },
  bill: { linear: BillLinear, bold: BillBold },
  handMoney: { linear: HandMoneyLinear, bold: HandMoneyBold },
  wallet: { linear: WalletLinear, bold: WalletBold },
  laptop: { linear: LaptopLinear, bold: LaptopBold },
  document: { linear: DocumentLinear, bold: DocumentBold },
  chat: { linear: ChatLinear, bold: ChatBold },
  megaphone: { linear: MegaphoneLinear, bold: MegaphoneBold },
  stars: { linear: StarsLinear, bold: StarsBold },
  userId: { linear: UserIdLinear, bold: UserIdBold },
  structure: { linear: StructureLinear, bold: StructureBold },
  info: { linear: InfoLinear, bold: InfoBold },
  checklist: { linear: ChecklistLinear, bold: ChecklistBold },
  calendarDate: { linear: CalendarDateLinear, bold: CalendarDateBold },
  calendarCheck: { linear: CalendarCheckLinear, bold: CalendarCheckBold },
  company: { linear: CompanyLinear, bold: CompanyBold },
  case: { linear: CaseLinear, bold: CaseBold },
  sun: { linear: SunLinear, bold: SunBold },
  dollar: { linear: DollarLinear, bold: DollarBold },
  userPlus: { linear: UserPlusLinear, bold: UserPlusBold },
  logout: { linear: LogoutLinear, bold: LogoutBold },
  search: { linear: SearchLinear, bold: SearchBold },
  bell: { linear: BellLinear, bold: BellBold },
} satisfies Record<string, NavIcon>;
