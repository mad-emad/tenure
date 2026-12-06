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
        query: { useQuery: true, signal: true },
      },
    },
  },
});
