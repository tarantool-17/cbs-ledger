import { expect, test } from "@playwright/test";
import { create } from "./page";

// test.sh has stopped the database.

test("the page says that the ledger is unavailable and shows no made-up figures", async ({ page }) => {
  await page.goto("/");
  await expect(page.getByRole("alert").filter({ hasText: "The ledger could not be loaded." })).toBeVisible();
  await expect(page.getByText("€0.00")).toHaveCount(0);

  await create(page, "OUTAGE", "1");
  await expect(page.getByRole("alert").filter({ hasText: "Trying again is safe" })).toBeVisible();
});

for (const [name, url] of [["web app", "http://localhost:3000"], ["API", process.env.API_URL]]) {
  test(`the ${name} answers 503`, async ({ request }) => {
    const response = await request.get(`${url}/api/ledger`);
    expect(response.status()).toBe(503);
    expect(await response.json()).toMatchObject({ code: "ledger_unavailable" });
  });
}
