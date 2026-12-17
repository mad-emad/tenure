"use client";

import { useCallback, useRef, useState } from "react";
import { startDemo, startOver } from "@/lib/api/generated/demo/demo";
import type { DemoStartResponse } from "@/lib/api/generated/model";
import { ApiError } from "@/lib/api/problem";
import { keepDemoReturn } from "@/lib/demo-return";
import { forgetStartKey, type StartRequest, startKey } from "../demo-storage";

/** A limit's refusal the page explains (09-demo.md §7). */
export type Refusal = "demo.address_limit" | "demo.busy" | "demo.capacity_reached";

export type StartState =
  | { phase: "idle" }
  | { phase: "working"; slow: boolean }
  | { phase: "stalled" }
  | { phase: "ready"; started: DemoStartResponse }
  | { phase: "refused"; refusal: Refusal; detail: string | undefined }
  | { phase: "failed" };

// Step 5 of 09-demo.md §2.1: a line after 8 s; after 20 s the client stops waiting.
const slowAfter = 8_000;
const stallAfter = 20_000;

const refusals = new Set<string>(["demo.address_limit", "demo.busy", "demo.capacity_reached"]);

function isRefusal(code: string | undefined): code is Refusal {
  return code !== undefined && refusals.has(code);
}

function browserZone(): string {
  return new Intl.DateTimeFormat().resolvedOptions().timeZone;
}

/**
 * One start or start-over with the tab's key. A key whose demo has ended is forgotten and the
 * request sent once more with a new one (DEMO-03).
 */
async function send(kind: StartRequest, signal: AbortSignal): Promise<DemoStartResponse> {
  const request = kind === "startOver" ? startOver : startDemo;
  const once = () =>
    request({ timeZone: browserZone() }, { headers: { "Idempotency-Key": startKey() }, signal });
  try {
    return await once();
  } catch (error) {
    if (error instanceof ApiError && error.code === "demo.expired") {
      forgetStartKey();
      return once();
    }
    throw error;
  }
}

function failureOf(error: unknown): StartState {
  const problem = error instanceof ApiError ? error : undefined;
  return isRefusal(problem?.code)
    ? { phase: "refused", refusal: problem.code, detail: problem.detail }
    : { phase: "failed" };
}

/**
 * Starts a demo or starts over (09-demo.md §2.1 steps 3 to 5): one request, the slow and stalled
 * states, and the refusals. "Try again" sends the same request with the same key, so a start that
 * finished meanwhile is answered, not repeated.
 */
export function useDemoStart() {
  const [state, setState] = useState<StartState>({ phase: "idle" });
  const attempt = useRef(0);
  const last = useRef<StartRequest>("start");

  const run = useCallback(async (kind: StartRequest): Promise<void> => {
    const id = ++attempt.current;
    last.current = kind;
    const controller = new AbortController();
    const current = () => attempt.current === id;
    setState({ phase: "working", slow: false });
    const slow = setTimeout(
      () => current() && setState({ phase: "working", slow: true }),
      slowAfter,
    );
    const stall = setTimeout(() => {
      if (current()) {
        controller.abort();
        setState({ phase: "stalled" });
      }
    }, stallAfter);
    try {
      const started = await send(kind, controller.signal);
      if (current()) {
        // The key stays in the browser as the way back in after a sign-out (DEMO-03).
        keepDemoReturn(startKey(), started.expiresAt);
        forgetStartKey();
        setState({ phase: "ready", started });
      }
    } catch (error) {
      if (current() && !controller.signal.aborted) {
        setState(failureOf(error));
      }
    } finally {
      clearTimeout(slow);
      clearTimeout(stall);
    }
  }, []);

  const retry = useCallback(() => run(last.current), [run]);
  const reset = useCallback(() => {
    attempt.current++;
    setState({ phase: "idle" });
  }, []);

  return { state, run, retry, reset };
}
