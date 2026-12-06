import { defineConfig } from "orval";

// The typed client and TanStack Query options, generated from the committed contract
// (05-architecture.md §5.6, 06-tooling.md TOOL-19). Never edit the output.
export default defineConfig({
  tenure: {
    input: { target: "../../contracts/openapi.json" },
    output: {
      mode: "tags-split",
      target: "src/lib/api/generated",
      schemas: "src/lib/api/generated/model",
      client: "react-query",
      httpClient: "fetch",
      clean: true,
      override: {
        mutator: { path: "src/lib/api/fetcher.ts", name: "apiFetch" },
        fetch: { includeHttpResponseReturnType: false },
        // No `useQuery` or `useMutation` here: left unset, Orval makes a query hook of each GET
        // and a mutation hook of each other method (WEB-17). Setting `useQuery: true` would turn
        // POST, PUT and DELETE into queries as well.
        query: { signal: true },
        // The invitation preview is sent as POST but changes nothing (04-security.md SEC-87), so
        // it stays a query: the activate page reads it with one.
        operations: {
          PreviewInvitation: { query: { useQuery: true, useMutation: false } },
        },
      },
    },
  },
});
