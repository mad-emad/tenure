"use client";

import { useEffect, useState } from "react";

/** The current time, read again every `every` milliseconds (the bar's minute, 09-demo.md §4.3). */
export function useNow(every: number): Date {
  const [now, setNow] = useState(() => new Date());
  useEffect(() => {
    const id = setInterval(() => setNow(new Date()), every);
    return () => clearInterval(id);
  }, [every]);
  return now;
}
