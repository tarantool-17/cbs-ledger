import { defineConfig, devices } from "@playwright/test";

const port = 3100;
const results = process.env.RESULTS_DIR ?? "../test-results";

export default defineConfig({
  testDir: "tests",
  fullyParallel: true,
  forbidOnly: true,
  outputDir: `${results}/frontend-artifacts`,
  reporter: [["list"], ["junit", { outputFile: `${results}/frontend.xml` }]],
  use: { ...devices["Desktop Chrome"], baseURL: `http://localhost:${port}`, trace: "retain-on-failure" },
  webServer: {
    // The production build. The API is simulated in the browser, so none has to run.
    command: "cp -R .next/static .next/standalone/.next/ && node .next/standalone/server.js",
    env: { PORT: String(port), HOSTNAME: "127.0.0.1" },
    url: `http://localhost:${port}`,
  },
});
