"use client";

import { parseAsString, useQueryState } from "nuqs";
import { useEffect, useSyncExternalStore } from "react";
import { type HomeDesignId, homeDesignOf } from "../../home-model";

// Which home design shows: `?design=3` in the address, and, so the Home link in the menu keeps
// the choice, the last one picked in this browser. Nothing is stored on the server.
const recordName = "tenure.home.design";
const changed = "tenure:home-design";

function readStored(): string | null {
  try {
    return localStorage.getItem(recordName);
  } catch {
    return null;
  }
}

function store(id: HomeDesignId): void {
  try {
    localStorage.setItem(recordName, id);
  } catch {
    // A blocked store: the address still carries the choice.
  }
  window.dispatchEvent(new Event(changed));
}

function subscribe(onChange: () => void): () => void {
  window.addEventListener(changed, onChange);
  window.addEventListener("storage", onChange);
  return () => {
    window.removeEventListener(changed, onChange);
    window.removeEventListener("storage", onChange);
  };
}

export function useHomeDesign(): [HomeDesignId, (id: HomeDesignId) => void] {
  const [param, setParam] = useQueryState("design", parseAsString);
  const stored = useSyncExternalStore(subscribe, readStored, () => null);
  const fromAddress = homeDesignOf(param);
  // A design opened by its link becomes the one this browser remembers.
  useEffect(() => {
    if (fromAddress !== null && fromAddress !== stored) {
      store(fromAddress);
    }
  }, [fromAddress, stored]);
  const choose = (id: HomeDesignId) => {
    store(id);
    void setParam(id === "current" ? null : id);
  };
  return [fromAddress ?? homeDesignOf(stored) ?? "current", choose];
}
