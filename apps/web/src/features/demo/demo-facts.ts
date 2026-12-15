import { ClockCircleIcon } from "@solar-icons/react/linear/clock-circle";
import { ShieldCheckIcon } from "@solar-icons/react/linear/shield-check";
import { UsersGroupRoundedIcon } from "@solar-icons/react/linear/users-group-rounded";
import type { StageFact } from "./components/stage-parts";

/** What a demo is, in three lines (09-demo.md §2.2 and §2.4), for the pages that start one. */
export function demoFacts(lifetimeHours: number): StageFact[] {
  return [
    {
      icon: ShieldCheckIcon,
      title: "A private workspace",
      text: "Yours alone, with nothing to sign up for.",
    },
    {
      icon: UsersGroupRoundedIcon,
      title: "A made-up company of 56 people",
      text: "Enter as an Admin, a team lead or a contributor.",
    },
    {
      icon: ClockCircleIcon,
      title: `Deleted after ${String(lifetimeHours)} hours`,
      text: "A new one takes a few seconds to start.",
    },
  ];
}
