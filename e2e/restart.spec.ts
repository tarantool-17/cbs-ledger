import { expect, test } from "@playwright/test";
import { expectPageMatchesApi, row, type State } from "./page";

// test.sh has removed and recreated every container, and passes the state from before.

test("the ledger and the page are the same as before", async ({ page }) => {
  const before: State = JSON.parse(process.env.EXPECTED_STATE!);
  expect(before.transactions.map((t) => t.reference)).toEqual(["TX-005", "TX-003", "TX-002", "TX-001"]);

  await page.goto("/");
  await expect(row(page, "TX-001")).toBeVisible();
  expect(await expectPageMatchesApi(page)).toEqual(before);
});
