import { useEffect, useState } from "react";

// A dialog opened without a trigger of its own (the page mounts it when a tile is chosen) has
// nowhere to send the focus when it closes: Radix returns it only to a `DialogTrigger`, so it
// would fall to the page's top. This remembers what had the focus when the dialog was first
// drawn, the tile, and gives it back when the dialog unmounts (A11Y-08).
export function useReturnFocus(): void {
  const [opener] = useState(() =>
    typeof document === "undefined" ? null : document.activeElement,
  );
  useEffect(
    () => () => {
      if (opener instanceof HTMLElement && opener.isConnected) {
        opener.focus();
      }
    },
    [opener],
  );
}
