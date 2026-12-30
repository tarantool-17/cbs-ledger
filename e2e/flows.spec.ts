import { expect, test } from "@playwright/test";
import { act, apiState, balance, create, expectPageMatchesApi, row } from "./page";

// The tests build on each other, on a ledger that starts fresh.
test.describe.configure({ mode: "serial" });

test.beforeEach(({ page }) => page.goto("/"));

test("a fresh ledger has €1,000.00", async ({ page }) => {
  await expect(page.getByText("There are no transactions yet.")).toBeVisible();
  const { ledger } = await expectPageMatchesApi(page);
  expect(ledger).toEqual({ currency: "EUR", bookedMinor: 100_000, reservedMinor: 0, availableMinor: 100_000 });
});

test("the brief's example: reserve €200, then unwind", async ({ page }) => {
  await create(page, "TX-001", "200");
  await expect(balance(page, "Available")).toContainText("€800.00");
  await expect(balance(page, "Reserved")).toContainText("€200.00");
  await expect(balance(page, "Booked")).toContainText("€1,000.00");
  await expectPageMatchesApi(page);

  await act(page, "TX-001", "Unwind");
  await expect(row(page, "TX-001")).toContainText("Unwound");
  const { ledger } = await expectPageMatchesApi(page);
  expect(ledger).toMatchObject({ bookedMinor: 100_000, reservedMinor: 0, availableMinor: 100_000 });
});

test("the brief's example: reserve €200, then commit", async ({ page }) => {
  await create(page, "TX-002", "200");
  await act(page, "TX-002", "Commit");
  await expect(row(page, "TX-002")).toContainText("Committed");
  const { ledger } = await expectPageMatchesApi(page);
  expect(ledger).toMatchObject({ bookedMinor: 80_000, reservedMinor: 0, availableMinor: 80_000 });
});

test("a page refresh shows the same state", async ({ page }) => {
  await create(page, "TX-003", "49.99");
  await expect(row(page, "TX-003")).toBeVisible();
  const before = await expectPageMatchesApi(page);
  await page.reload();
  expect(await expectPageMatchesApi(page)).toEqual(before);
});

test("refusals are explained and change nothing", async ({ page }) => {
  await expect(row(page, "TX-003")).toBeVisible();
  const before = await apiState();
  const alert = (text: string) => expect(page.getByRole("alert").filter({ hasText: text })).toBeVisible();

  await create(page, "TX-004", "750.02"); // one cent more than is available
  await alert("Not enough money");
  await create(page, "TX-003", "50");
  await alert("different amount");
  await create(page, "TX-004", "1,000");
  await alert("Do not use commas");

  expect(await apiState()).toEqual(before);
  await expectPageMatchesApi(page);
});

test("repeating a creation changes nothing", async ({ page }) => {
  await expect(row(page, "TX-003")).toBeVisible();
  const before = await apiState();
  await create(page, "TX-003", "49.99");
  await expect(page.getByRole("status")).toContainText("already existed");
  expect(await expectPageMatchesApi(page)).toEqual(before);
});

test("a commit in one window is respected in another", async ({ page, context }) => {
  await create(page, "TX-005", "10");
  await expect(row(page, "TX-005")).toBeVisible();
  const other = await context.newPage();
  await other.goto("/");
  await act(other, "TX-005", "Commit");
  await expect(row(other, "TX-005")).toContainText("Committed");

  // Sent directly, because the first window may already have reloaded and removed its button.
  const response = await page.evaluate(() => fetch("/api/suspenses/TX-005/unwind", { method: "POST" }).then((r) => r.status));
  expect(response).toBe(409);
  await page.evaluate(() => window.dispatchEvent(new Event("focus")));
  await expect(row(page, "TX-005")).toContainText("Committed");
  await expectPageMatchesApi(page);
});
