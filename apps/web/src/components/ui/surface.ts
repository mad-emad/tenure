// The one surface of menus, list pickers and popovers (10-interface.md UI-52): dark glass in
// both themes, 14 px corners with a 4 px inset, so the 10 px items inside run parallel to it
// (UI-13). `surface-glass` (globals.css) re-points the fills and quiet text inside it, so items,
// ghost buttons, calendar days and skeletons need no glass classes of their own.
export const glassSurface =
  "dark surface-glass rounded-lg bg-glass/88 p-1 text-foreground backdrop-blur-xl";

/** Opens from its trigger (UI-18): 150 ms, 95% to full size, the strong ease-out. */
export const overlayMotion =
  "duration-150 ease-out data-[state=closed]:animate-out data-[state=closed]:fade-out-0 data-[state=closed]:zoom-out-95 data-[state=open]:animate-in data-[state=open]:fade-in-0 data-[state=open]:zoom-in-95";

/** A row of a menu or list on the glass: 10 px corners, filled under the pointer or keyboard. */
export const glassItem =
  "relative flex cursor-default items-center gap-2 rounded-md px-2 py-2 text-sm outline-none select-none focus:bg-accent focus:text-accent-foreground data-[disabled]:pointer-events-none data-[disabled]:text-muted-foreground [&_svg]:pointer-events-none [&_svg]:shrink-0 [&_svg:not([class*='size-'])]:size-4";
