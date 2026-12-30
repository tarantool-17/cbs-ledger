import { defineConfig, devices } from "@playwright/test";

const { RESULTS_DIR, SUITE } = process.env;

export default defineConfig({
  testDir: ".",
  testMatch: `${SUITE}.spec.ts`,
  workers: 1, // the tests share one ledger
  outputDir: `${RESULTS_DIR}/e2e-artifacts`,
  reporter: [["list"], ["junit", { outputFile: `${RESULTS_DIR}/e2e-${SUITE}.xml` }]],
  use: { ...devices["Desktop Chrome"], baseURL: "http://localhost:3000", trace: "retain-on-failure" },
});
