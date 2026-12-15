"use client";

import { HamburgerMenuIcon } from "@solar-icons/react/linear/hamburger-menu";
import { SidebarCloseIcon } from "@solar-icons/react/linear/sidebar-close";
import { SidebarOpenIcon } from "@solar-icons/react/linear/sidebar-open";
import { ScrollArea as ScrollAreaPrimitive, Slot } from "radix-ui";
import {
  type ComponentProps,
  createContext,
  type ReactNode,
  useCallback,
  useContext,
  useMemo,
  useState,
} from "react";
import { cn } from "@/lib/utils";
import { ScrollArea } from "./scroll-area";
import { IconButton } from "./icon-button";
import { sidebarCookie } from "./sidebar-cookie";
import { Sheet, SheetContent, SheetDescription, SheetTitle } from "./sheet";
import { Tooltip, TooltipContent, TooltipTrigger } from "./tooltip";
import { useIsMobile } from "./use-is-mobile";

// The shell's sidebar (10-interface.md UI-51): beside the page from `md`, either open (16.5 rem)
// or collapsed to a 4.5 rem icon rail, and an 18 rem sheet from the start side below `md`. The
// choice is kept in a cookie, so the server renders the right width and nothing jumps on load.

type SidebarContextValue = {
  openMobile: boolean;
  setOpenMobile: (open: boolean) => void;
  isMobile: boolean;
  /** True when the rail shows icons only; never on phones, where the sidebar is a sheet. */
  collapsed: boolean;
  toggleCollapsed: () => void;
};

const SidebarContext = createContext<SidebarContextValue | null>(null);

export function useSidebar(): SidebarContextValue {
  const value = useContext(SidebarContext);
  if (value === null) {
    throw new Error("useSidebar must be used inside SidebarProvider.");
  }
  return value;
}

export function SidebarProvider({
  defaultCollapsed = false,
  children,
}: {
  defaultCollapsed?: boolean;
  children: ReactNode;
}) {
  const isMobile = useIsMobile();
  const [openMobile, setOpenMobile] = useState(false);
  const [rail, setRail] = useState(defaultCollapsed);
  const toggleCollapsed = useCallback(() => {
    setRail((current) => {
      const next = !current;
      // A preference of the device, not a record: a year, readable by the server's first render.
      document.cookie = `${sidebarCookie}=${next ? "collapsed" : "open"}; path=/; max-age=31536000; samesite=lax`;
      return next;
    });
  }, []);
  const collapsed = rail && !isMobile;
  const value = useMemo(
    () => ({ openMobile, setOpenMobile, isMobile, collapsed, toggleCollapsed }),
    [openMobile, isMobile, collapsed, toggleCollapsed],
  );

  return (
    <SidebarContext value={value}>
      <div
        data-collapsed={collapsed}
        className="group/sidebar-wrapper flex min-h-dvh w-full bg-sidebar [--sidebar-width:16.5rem] data-[collapsed=true]:[--sidebar-width:4.5rem] md:h-dvh md:overflow-hidden"
      >
        {children}
      </div>
    </SidebarContext>
  );
}

export function Sidebar({ children }: { children: ReactNode }) {
  const { openMobile, setOpenMobile, isMobile } = useSidebar();

  if (isMobile) {
    return (
      <Sheet open={openMobile} onOpenChange={setOpenMobile}>
        <SheetContent
          side="start"
          showClose={false}
          scroll={false}
          className="w-72 gap-0 bg-sidebar p-0 text-sidebar-foreground sm:max-w-72"
        >
          <SheetTitle className="sr-only">Navigation</SheetTitle>
          <SheetDescription className="sr-only">The pages you can open.</SheetDescription>
          <nav aria-label="Navigation" data-sidebar="sidebar" className="flex h-full flex-col">
            {children}
          </nav>
        </SheetContent>
      </Sheet>
    );
  }

  // The width moves on the gap and the panel together, so the page and the rail stay joined.
  // Width is a layout property, but nothing else can resize the page beside it; it happens on a
  // click, a few times a day, and lasts 200 ms on the strong ease-out (10-interface.md UI-18).
  return (
    <div className="peer hidden text-sidebar-foreground md:block">
      <div
        data-slot="sidebar-gap"
        className="w-(--sidebar-width) transition-[width] duration-200 ease-out"
      />
      <div
        data-slot="sidebar-container"
        className="fixed inset-y-0 start-0 z-10 hidden h-dvh w-(--sidebar-width) p-2 transition-[width] duration-200 ease-out md:flex"
      >
        <nav
          aria-label="Navigation"
          data-sidebar="sidebar"
          className="flex size-full flex-col overflow-x-clip"
        >
          {children}
        </nav>
      </div>
    </div>
  );
}

// Hidden things fade, and lose visibility so a collapsed rail never tabs into them. Words leave
// fast (100 ms) before the sidebar narrows far enough to clip them, and return only once it is
// wide again (after 100 ms, over 150 ms); the rail's own marks do the opposite. Every label, row
// and the wordmark use these two, so the whole sidebar changes as one.
const wordsOut =
  "transition-[opacity,visibility] ease-out duration-150 delay-100 group-data-[collapsed=true]/sidebar-wrapper:duration-100 group-data-[collapsed=true]/sidebar-wrapper:delay-0";
export const hiddenWhenCollapsed = cn(
  wordsOut,
  "group-data-[collapsed=true]/sidebar-wrapper:invisible group-data-[collapsed=true]/sidebar-wrapper:opacity-0",
);
export const hiddenWhenOpen =
  "transition-[opacity,visibility] ease-out duration-100 group-data-[collapsed=true]/sidebar-wrapper:duration-150 group-data-[collapsed=true]/sidebar-wrapper:delay-100 group-data-[collapsed=false]/sidebar-wrapper:invisible group-data-[collapsed=false]/sidebar-wrapper:opacity-0";

// Collapses the sidebar to its rail and opens it again. Open, it sits at the end of the header,
// beside the wordmark; on the rail it moves under the mark, centred like every other row.
export function SidebarToggle() {
  const { collapsed, toggleCollapsed } = useSidebar();
  return (
    <IconButton
      label={collapsed ? "Expand sidebar" : "Collapse sidebar"}
      tooltipSide={collapsed ? "right" : undefined}
      className="absolute end-2 top-3 group-data-[collapsed=true]/sidebar-wrapper:static max-md:hidden"
      onClick={toggleCollapsed}
    >
      {/* Solar names its icons for the panel's side: "close" shows the arrow that opens it. */}
      {collapsed ? (
        <SidebarCloseIcon aria-hidden className="size-5 rtl:-scale-x-100" />
      ) : (
        <SidebarOpenIcon aria-hidden className="size-5 rtl:-scale-x-100" />
      )}
    </IconButton>
  );
}

// From `md` the page scrolls inside this panel, not the window: the window never has a
// scrollbar, so a dialog or menu that locks scrolling has no width to make up and nothing
// shifts, and its overlay covers the whole screen (UI-51). The panel is the viewport of a scroll
// area that also covers the 8 px margin at its end, so the page's bar floats in that margin,
// outside the panel, like the sidebar's; it takes no width, so short and long pages match.
// Phones scroll the window as usual: there the viewport does not clip, so the app header stays
// sticky.
export function SidebarInset({ className, children }: ComponentProps<"div">) {
  return (
    <ScrollAreaPrimitive.Root
      type="hover"
      className="relative flex w-full min-w-0 flex-1 flex-col md:h-dvh md:py-2 md:pe-2 print:h-auto print:p-0"
    >
      <ScrollAreaPrimitive.Viewport
        data-slot="sidebar-inset"
        className={cn(
          "size-full bg-background max-md:overflow-visible! md:overscroll-contain md:rounded-xl md:shadow-card print:overflow-visible!",
          // Radix wraps the content in a table; a column that fills the panel keeps `main`
          // growing to the bottom and lets rows truncate their words.
          "[&>div]:flex! [&>div]:min-h-full [&>div]:flex-col",
          className,
        )}
      >
        {children}
      </ScrollAreaPrimitive.Viewport>
      <ScrollAreaPrimitive.Scrollbar
        orientation="vertical"
        className="hidden w-2 touch-none px-0.5 py-5 transition-opacity duration-150 ease-out select-none data-[state=hidden]:opacity-0 md:flex print:hidden"
      >
        <ScrollAreaPrimitive.Thumb className="relative flex-1 rounded-full bg-sidebar-border" />
      </ScrollAreaPrimitive.Scrollbar>
    </ScrollAreaPrimitive.Root>
  );
}

/** Opens the navigation sheet on phones; wider screens always show the sidebar. */
export function SidebarTrigger({ className }: { className?: string }) {
  const { setOpenMobile } = useSidebar();
  return (
    <IconButton label="Open navigation" className={className} onClick={() => setOpenMobile(true)}>
      <HamburgerMenuIcon aria-hidden className="size-5" />
    </IconButton>
  );
}

export function SidebarHeader({ className, ...props }: ComponentProps<"div">) {
  return <div className={cn("relative flex flex-col gap-2 p-2", className)} {...props} />;
}

export function SidebarFooter({ className, ...props }: ComponentProps<"div">) {
  return (
    <div
      className={cn("mt-auto flex flex-col gap-2 border-t border-sidebar-border p-2", className)}
      {...props}
    />
  );
}

// The scrolling middle of the sidebar. Its scrollbar floats over the rows instead of taking
// width, so opening a folder that makes the list scroll never moves a row sideways; it shows
// while the pointer is over the list or the list is scrolling.
export function SidebarContent({ className, children }: ComponentProps<"div">) {
  return (
    // Its thumb sits on the scroll area's end edge, 2 px further out than elsewhere, so it keeps
    // clear of the rows.
    <ScrollArea
      className="flex-1"
      scrollbarClassName="w-1.5 pe-0"
      thumbClassName="bg-sidebar-border"
    >
      <div className={cn("flex flex-col gap-2", className)}>{children}</div>
    </ScrollArea>
  );
}

export function SidebarGroup({ className, ...props }: ComponentProps<"section">) {
  return (
    <section className={cn("relative flex w-full min-w-0 flex-col p-2", className)} {...props} />
  );
}

export function SidebarGroupLabel({ className, children, ...props }: ComponentProps<"h2">) {
  return (
    <h2
      className={cn(
        "relative flex h-8 shrink-0 items-center px-2.5 text-xs font-medium whitespace-nowrap text-muted-foreground",
        // On the rail the words give way to a short hairline, pulled up so it sits midway
        // between the areas' icons (16 px each side). The words fade like every row's.
        "transition-[margin] duration-200 ease-out group-data-[collapsed=true]/sidebar-wrapper:-mt-6",
        "after:absolute after:inset-x-2.5 after:top-1/2 after:h-px after:bg-sidebar-border after:opacity-0 after:transition-opacity after:duration-100 group-data-[collapsed=true]/sidebar-wrapper:after:opacity-100 group-data-[collapsed=true]/sidebar-wrapper:after:delay-100 group-data-[collapsed=true]/sidebar-wrapper:after:duration-150",
        className,
      )}
      {...props}
    >
      <span className={hiddenWhenCollapsed}>{children}</span>
    </h2>
  );
}

export function SidebarMenu({ className, ...props }: ComponentProps<"ul">) {
  return <ul className={cn("flex w-full min-w-0 flex-col gap-1", className)} {...props} />;
}

export function SidebarMenuItem({ className, ...props }: ComponentProps<"li">) {
  return <li className={cn("relative", className)} {...props} />;
}

// A 40 px row whose hit area reaches 44 px: the `after` layer grows 2 px above and below, into
// the 4 px gap between rows, so neighbours never overlap (A11Y-16). The current page keeps the
// hover fill, with semibold text and the bold icon. The 10 px inset puts the 20 px icon in the
// middle of the 40 px rail; on the rail everything after the icon fades out, and a count badge
// moves onto the icon's corner.
const menuButtonClasses = cn(
  "relative flex h-10 w-full min-w-0 items-center gap-3 rounded-md px-2.5 text-start text-sm outline-none",
  "after:absolute after:inset-x-0 after:-inset-y-0.5",
  "transition-colors duration-150 ease-out hover:bg-sidebar-accent hover:text-sidebar-accent-foreground",
  "focus-visible:ring-2 focus-visible:ring-sidebar-ring",
  "data-[active=true]:bg-sidebar-accent data-[active=true]:font-semibold data-[active=true]:text-foreground",
  "[&>span]:truncate [&>svg]:size-5 [&>svg]:shrink-0",
  // Words follow `hiddenWhenCollapsed`: out in 100 ms at once, back after 100 ms over 150 ms.
  "[&>*]:transition-opacity [&>*]:delay-100 [&>*]:duration-150 [&>*]:ease-out",
  "group-data-[collapsed=true]/sidebar-wrapper:[&>*]:delay-0 group-data-[collapsed=true]/sidebar-wrapper:[&>*]:duration-100",
  "group-data-[collapsed=true]/sidebar-wrapper:[&>:not(:first-child,[data-slot=badge])]:opacity-0",
  "group-data-[collapsed=true]/sidebar-wrapper:[&>[data-slot=badge]]:absolute group-data-[collapsed=true]/sidebar-wrapper:[&>[data-slot=badge]]:start-5 group-data-[collapsed=true]/sidebar-wrapper:[&>[data-slot=badge]]:-top-0.5",
);

export type SidebarMenuButtonProps = ComponentProps<"button"> & {
  asChild?: boolean;
  isActive?: boolean;
  /** The row's name, shown beside it on the rail, where only the icon is visible. */
  tooltip?: string;
};

export function SidebarMenuButton({
  asChild = false,
  isActive = false,
  tooltip,
  className,
  ...props
}: SidebarMenuButtonProps) {
  const { collapsed } = useSidebar();
  const Comp = asChild ? Slot.Root : "button";
  const row = (
    <Comp data-active={isActive} className={cn(menuButtonClasses, className)} {...props} />
  );
  if (!collapsed || tooltip === undefined) {
    return row;
  }
  return (
    <Tooltip>
      <TooltipTrigger asChild>{row}</TooltipTrigger>
      <TooltipContent side="right" sideOffset={12}>
        {tooltip}
      </TooltipContent>
    </Tooltip>
  );
}

// The entries of a folder hang from a guide line under the folder's icon (its centre is 20 px
// from the row's start: 10 px padding and half of the 20 px icon).
export function SidebarMenuSub({ className, ...props }: ComponentProps<"ul">) {
  return (
    <ul
      className={cn(
        "ms-5 flex min-w-0 flex-col gap-1 border-s border-sidebar-border ps-2 pt-1",
        className,
      )}
      {...props}
    />
  );
}

// A folder's entry: text only. The current one darkens its stretch of the guide line.
export function SidebarMenuSubButton({
  isActive = false,
  className,
  ...props
}: ComponentProps<"a"> & { isActive?: boolean }) {
  return (
    <Slot.Root
      data-active={isActive}
      className={cn(
        menuButtonClasses,
        "before:absolute before:inset-y-2 before:-start-[9.5px] before:w-0.5 before:rounded-full before:bg-transparent before:transition-colors",
        "data-[active=true]:before:bg-foreground",
        className,
      )}
      {...props}
    />
  );
}
