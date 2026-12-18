import Link from "next/link";
import { routes } from "@/lib/routes";
import { cn } from "@/lib/utils";
import { type LandingDesignId, landingDesigns } from "./designs";

// A small bar at the bottom of the landing page while its design is being chosen: the page as it
// is today and the five candidates. It goes with the four designs that are not picked.
export function LandingSwitcher({ active }: { active: LandingDesignId | "current" }) {
  const items = [
    { id: "current", name: "Current", href: routes.landing },
    ...landingDesigns.map(({ id, name }) => ({ id, name, href: routes.landingDesign(id) })),
  ];
  return (
    <nav
      aria-label="Landing design"
      className="fixed inset-x-0 bottom-[max(0.75rem,env(safe-area-inset-bottom))] z-50 flex justify-center px-3"
    >
      <ul className="border-white/15 bg-neutral-900/85 text-white/70 shadow-lg flex max-w-full items-center gap-0.5 overflow-x-auto rounded-full border p-1 text-xs font-medium backdrop-blur-md">
        {items.map(({ id, name, href }, index) => (
          <li key={id}>
            <Link
              href={href}
              aria-current={id === active ? "page" : undefined}
              className={cn(
                "hover:text-white flex h-8 items-center gap-1.5 rounded-full px-3 whitespace-nowrap transition-colors duration-150",
                id === active && "bg-white text-neutral-900 hover:text-neutral-900",
              )}
            >
              {index === 0 ? null : <span className="tabular-nums opacity-60">{index}</span>}
              <span className={cn(index > 0 && id !== active && "hidden sm:inline")}>{name}</span>
            </Link>
          </li>
        ))}
      </ul>
    </nav>
  );
}
