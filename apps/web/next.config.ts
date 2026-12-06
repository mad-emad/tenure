import { fileURLToPath } from "node:url";
import type { NextConfig } from "next";

// Reads no environment variable: the API address is read per request (05-architecture.md WEB-14).
const nextConfig: NextConfig = {
  output: "standalone",
  outputFileTracingRoot: fileURLToPath(new URL("../..", import.meta.url)),
  typedRoutes: true,
  poweredByHeader: false,
  // AGENTS.md holds the text of 06-tooling.md section 6; `next dev` must not add its own blocks.
  agentRules: false,
  experimental: { agentUpgrade: false },
};

export default nextConfig;
