"use client";

import { PanelLeftIcon } from "lucide-react";
import { Slot } from "radix-ui";
import {
  type ComponentProps,
  createContext,
  type ReactNode,
  useCallback,
  useContext,
  useEffect,
  useMemo,
  useState,
} from "react";
import { cn } from "@/lib/utils";
import { IconButton } from "./icon-button";
import { sidebarCookie, sidebarCookieMaxAge } from "./sidebar-cookie";
import { Sheet, SheetContent, SheetDescription, SheetTitle } from "./sheet";
import { Tooltip, TooltipContent, TooltipTrigger } from "./tooltip";
import { useIsMobile } from "./use-is-mobile";

// The shell's sidebar (10-interface.md UI-51): inset variant, 15.8 rem wide, a 3 rem icon rail
// when collapsed, an 18 rem sheet from the start side below `md`; Ctrl B / Cmd B toggles it and
// the choice is kept in a cookie for 7 days.

type SidebarContextValue = {
  open: boolean;
  openMobile: boolean;
  setOpenMobile: (open: boolean) => void;
  isMobile: boolean;
  toggle: () => void;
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
  defaultOpen,
  children,
}: {
  defaultOpen: boolean;
  children: ReactNode;
}) {
  const isMobile = useIsMobile();
  const [open, setOpen] = useState(defaultOpen);
  const [openMobile, setOpenMobile] = useState(false);

  const toggle = useCallback(() => {
    if (isMobile) {
      setOpenMobile((value) => !value);
      return;
    }
    setOpen((value) => {
      // oxlint-disable-next-line unicorn/no-document-cookie -- the remembered sidebar state is a plain cookie the server layout reads (UI-51)
      document.cookie = `${sidebarCookie}=${String(!value)}; path=/; max-age=${String(sidebarCookieMaxAge)}; samesite=lax`;
      return !value;
    });
  }, [isMobile]);

  useEffect(() => {
    function onKeyDown(event: KeyboardEvent) {
      if (event.key.toLowerCase() === "b" && (event.metaKey || event.ctrlKey)) {
        event.preventDefault();
        toggle();
      }
    }
    window.addEventListener("keydown", onKeyDown);
    return () => window.removeEventListener("keydown", onKeyDown);
  }, [toggle]);

  const value = useMemo(
    () => ({ open, openMobile, setOpenMobile, isMobile, toggle }),
    [open, openMobile, isMobile, toggle],
  );

  return (
    <SidebarContext value={value}>
      <div className="group/sidebar-wrapper flex min-h-dvh w-full bg-sidebar [--sidebar-width-icon:3rem] [--sidebar-width:15.8rem]">
        {children}
      </div>
    </SidebarContext>
  );
}

export function Sidebar({ children }: { children: ReactNode }) {
  const { open, openMobile, setOpenMobile, isMobile } = useSidebar();

  if (isMobile) {
    return (
      <Sheet open={openMobile} onOpenChange={setOpenMobile}>
        <SheetContent
          side="start"
          showClose={false}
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

  return (
    <div
      className="group peer hidden text-sidebar-foreground md:block"
      data-state={open ? "expanded" : "collapsed"}
      data-collapsible={open ? "" : "icon"}
    >
      <div
        data-slot="sidebar-gap"
        className="w-(--sidebar-width) transition-[width] duration-200 ease-out group-data-[collapsible=icon]:w-[calc(var(--sidebar-width-icon)+1rem)]"
      />
      <div
        data-slot="sidebar-container"
        className="fixed inset-y-0 start-0 z-10 hidden h-dvh w-(--sidebar-width) p-2 transition-[width] duration-200 ease-out group-data-[collapsible=icon]:w-[calc(var(--sidebar-width-icon)+1rem+2px)] md:flex"
      >
        <nav aria-label="Navigation" data-sidebar="sidebar" className="flex size-full flex-col">
          {children}
        </nav>
      </div>
    </div>
  );
}

export function SidebarInset({ className, ...props }: ComponentProps<"div">) {
  return (
    <div
      data-slot="sidebar-inset"
      className={cn(
        "relative flex w-full min-w-0 flex-1 flex-col bg-background md:m-2 md:ms-0 md:rounded-lg md:shadow-card md:peer-data-[state=collapsed]:ms-2",
        className,
      )}
      {...props}
    />
  );
}

export function SidebarTrigger({ className }: { className?: string }) {
  const { toggle } = useSidebar();
  return (
    <IconButton label="Toggle navigation" size="sm" className={className} onClick={toggle}>
      <PanelLeftIcon aria-hidden className="rtl:rotate-180" />
    </IconButton>
  );
}

export function SidebarHeader({ className, ...props }: ComponentProps<"div">) {
  return <div className={cn("flex flex-col gap-2 p-2", className)} {...props} />;
}

export function SidebarFooter({ className, ...props }: ComponentProps<"div">) {
  return <div className={cn("mt-auto flex flex-col gap-2 p-2", className)} {...props} />;
}

export function SidebarContent({ className, ...props }: ComponentProps<"div">) {
  return (
    <div
      className={cn(
        "flex min-h-0 flex-1 flex-col gap-2 overflow-auto group-data-[collapsible=icon]:overflow-hidden",
        className,
      )}
      {...props}
    />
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
        "flex h-8 shrink-0 items-center px-2 text-xs font-medium text-sidebar-foreground/70 group-data-[collapsible=icon]:sr-only",
        className,
      )}
      {...props}
    >
      {children}
    </h2>
  );
}

export function SidebarMenu({ className, ...props }: ComponentProps<"ul">) {
  return <ul className={cn("flex w-full min-w-0 flex-col gap-1", className)} {...props} />;
}

export function SidebarMenuItem({ className, ...props }: ComponentProps<"li">) {
  return <li className={cn("relative", className)} {...props} />;
}

// The active entry: `font-medium text-primary` and a 3 by 16 px bar in `primary` at the start edge.
const menuButtonClasses = cn(
  "relative flex h-8 w-full min-w-0 items-center gap-2 overflow-hidden rounded-md p-2 text-start text-sm outline-none",
  "transition-colors duration-150 ease-out hover:bg-sidebar-accent hover:text-sidebar-accent-foreground",
  "focus-visible:ring-2 focus-visible:ring-sidebar-ring",
  "data-[active=true]:font-medium data-[active=true]:text-primary",
  "data-[active=true]:before:absolute data-[active=true]:before:start-0 data-[active=true]:before:h-4 data-[active=true]:before:w-[3px] data-[active=true]:before:rounded-full data-[active=true]:before:bg-primary",
  "group-data-[collapsible=icon]:size-8 [&>span]:truncate [&>svg]:size-4 [&>svg]:shrink-0",
);

export type SidebarMenuButtonProps = ComponentProps<"button"> & {
  asChild?: boolean;
  isActive?: boolean;
  /** Shown as a tooltip when the sidebar is collapsed to its icon rail. */
  tooltip: string;
};

export function SidebarMenuButton({
  asChild = false,
  isActive = false,
  tooltip,
  className,
  ...props
}: SidebarMenuButtonProps) {
  const { open, isMobile } = useSidebar();
  const Comp = asChild ? Slot.Root : "button";
  const button = (
    <Comp data-active={isActive} className={cn(menuButtonClasses, className)} {...props} />
  );
  return (
    <Tooltip>
      <TooltipTrigger asChild>{button}</TooltipTrigger>
      <TooltipContent side="right" hidden={open || isMobile}>
        {tooltip}
      </TooltipContent>
    </Tooltip>
  );
}

export function SidebarMenuSub({ className, ...props }: ComponentProps<"ul">) {
  return (
    <ul
      className={cn(
        "ms-4 flex min-w-0 flex-col gap-1 border-s border-sidebar-border px-2 py-1 group-data-[collapsible=icon]:hidden",
        className,
      )}
      {...props}
    />
  );
}

export function SidebarMenuSubButton({
  isActive = false,
  className,
  ...props
}: ComponentProps<"a"> & { isActive?: boolean }) {
  return (
    <Slot.Root
      data-active={isActive}
      className={cn(menuButtonClasses, "h-7", className)}
      {...props}
    />
  );
}
