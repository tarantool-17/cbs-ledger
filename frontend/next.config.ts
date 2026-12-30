import type { NextConfig } from "next";

// Read at build time. Inside Compose the API is always http://api:8080.
const apiUrl = process.env.API_URL ?? "http://api:8080";

const config: NextConfig = {
  output: "standalone",
  poweredByHeader: false,
  // Stops "next dev" from writing an AGENTS.md into the repository.
  agentRules: false,
  experimental: { agentUpgrade: false },
  rewrites: async () => [{ source: "/api/:path*", destination: `${apiUrl}/api/:path*` }],
};

export default config;
