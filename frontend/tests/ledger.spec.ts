import type { Page } from "@playwright/test";
import type { ErrorCode } from "../lib/api";
import { expect, problem, test } from "./fake-ledger";

const balance = (page: Page, name: "Booked" | "Reserved" | "Available") => page.getByRole("group", { name: `${name} balance` });
const row = (page: Page, reference: string) => page.getByRole("row").filter({ has: page.getByRole("rowheader", { name: reference, exact: true }) });
// Next.js adds an empty alert of its own.
const alert = (page: Page, text: string | RegExp) => page.getByRole("alert").filter({ hasText: text });

async function expectBalances(page: Page, booked: string, reserved: string, available: string) {
  await expect(balance(page, "Booked")).toContainText(booked);
  await expect(balance(page, "Reserved")).toContainText(reserved);
  await expect(balance(page, "Available")).toContainText(available);
}

async function submit(page: Page, reference: string, amount: string) {
  await page.getByLabel("Reference").fill(reference);
  await page.getByLabel("Amount").fill(amount);
  await page.getByRole("button", { name: "Create suspense" }).click();
}

test.describe("showing the ledger", () => {
  test("shows the initial balances and an empty list", async ({ page, ledger: _ }) => {
    await page.goto("/");
    await expectBalances(page, "€1,000.00", "€0.00", "€1,000.00");
    await expect(page.getByText("There are no transactions yet.")).toBeVisible();
  });

  test("lists transactions newest first, with actions only for active ones", async ({ page, ledger }) => {
    ledger.add("A", 100, "Committed");
    ledger.add("B", 250, "Unwound");
    ledger.add("C", 20_000);
    await page.goto("/");

    await expect(page.getByRole("rowheader")).toHaveText(["C", "B", "A"]);
    for (const [reference, amount, status, buttons] of [["A", "€1.00", "Committed", 0], ["B", "€2.50", "Unwound", 0], ["C", "€200.00", "Suspense", 2]] as const) {
      await expect(row(page, reference)).toContainText(amount);
      await expect(row(page, reference).getByText(status, { exact: true })).toBeVisible();
      await expect(row(page, reference).getByRole("button")).toHaveCount(buttons);
    }
    await expectBalances(page, "€999.00", "€200.00", "€799.00");
  });

  test("never shows missing values as zero, and can try again", async ({ page, ledger }) => {
    ledger.override = () => problem(503, "ledger_unavailable");
    await page.goto("/");
    await expect(alert(page, "The ledger could not be loaded.")).toBeVisible();
    await expect(balance(page, "Booked")).toContainText("–");
    await expect(page.getByText("€0.00")).toHaveCount(0);
    await expect(page.getByText("There are no transactions yet.")).toHaveCount(0);

    ledger.override = undefined;
    await page.getByRole("button", { name: "Try again" }).click();
    await expectBalances(page, "€1,000.00", "€0.00", "€1,000.00");
    await expect(alert(page, "could not be loaded")).toHaveCount(0);
  });

  test("shows changes made elsewhere when the window becomes active", async ({ page, ledger }) => {
    await page.goto("/");
    await expectBalances(page, "€1,000.00", "€0.00", "€1,000.00");
    ledger.add("ELSEWHERE", 5_000);
    await page.evaluate(() => window.dispatchEvent(new Event("focus")));
    await expect(row(page, "ELSEWHERE")).toBeVisible();
    await expectBalances(page, "€1,000.00", "€50.00", "€950.00");
  });

  test("keeps the last figures and says so when a later reload fails", async ({ page, ledger }) => {
    ledger.add("A", 5_000);
    await page.goto("/");
    await expect(row(page, "A")).toBeVisible();
    ledger.override = () => "disconnect";
    await page.evaluate(() => window.dispatchEvent(new Event("focus")));
    await expect(alert(page, "may be out of date")).toBeVisible();
    await expectBalances(page, "€1,000.00", "€50.00", "€950.00");
  });

  test("ignores an older answer that arrives after a newer one", async ({ page, ledger }) => {
    await page.goto("/");
    await expectBalances(page, "€1,000.00", "€0.00", "€1,000.00");

    let release = () => {};
    const held = new Promise<void>((resolve) => (release = resolve));
    const outdated = { status: 200, body: ledger.ledger };
    let first = true;
    ledger.override = async (_, path) => {
      if (path !== "/api/ledger" || !first) return undefined;
      first = false;
      await held;
      return outdated;
    };
    const focus = () => page.evaluate(() => window.dispatchEvent(new Event("focus")));
    await focus(); // the slow, soon outdated reload
    await expect.poll(() => first).toBe(false);
    ledger.add("NEW", 5_000);
    await focus();
    await expectBalances(page, "€1,000.00", "€50.00", "€950.00");

    const late = page.waitForResponse("**/api/ledger");
    release();
    await (await late).finished();
    await page.waitForTimeout(200); // gives a wrong update time to appear
    await expectBalances(page, "€1,000.00", "€50.00", "€950.00");
  });
});

for (const [device, viewport] of [["phone", { width: 360, height: 740 }], ["desktop", { width: 1100, height: 900 }]] as const) {
  test(`fits on a ${device}, even with the longest reference`, async ({ page, ledger }) => {
    ledger.add("x".repeat(100), 90_000);
    ledger.add("TX-001", 10_000);
    await page.setViewportSize(viewport);
    await page.goto("/");
    const wrapper = page.locator(".table-scroll");
    expect(await wrapper.evaluate((e) => e.scrollWidth - e.clientWidth)).toBe(0);
    expect(await page.evaluate(() => document.documentElement.scrollWidth - window.innerWidth)).toBe(0);
    for (const button of await row(page, "TX-001").getByRole("button").all()) {
      await button.scrollIntoViewIfNeeded(); // down the page; the checks above rule out scrolling sideways
      await expect(button).toBeInViewport({ ratio: 1 });
    }
  });
}

test.describe("creating a suspense", () => {
  test("sends exact cents, confirms, clears the form and updates the page", async ({ page, ledger }) => {
    await page.goto("/");
    await submit(page, "TX-001", "200");

    await expect(page.getByRole("status")).toHaveText("The money has been reserved.");
    expect(ledger.posts).toEqual([{ path: "/api/suspenses", body: { reference: "TX-001", amountMinor: 20_000 } }]);
    await expect(page.getByLabel("Reference")).toHaveValue("");
    await expect(page.getByLabel("Amount")).toHaveValue("");
    await expect(row(page, "TX-001")).toContainText("€200.00");
    await expectBalances(page, "€1,000.00", "€200.00", "€800.00");
  });

  test("works with the keyboard alone", async ({ page, ledger }) => {
    await page.goto("/");
    await page.keyboard.press("Tab");
    await page.keyboard.type("KEYS");
    await page.keyboard.press("Tab");
    await page.keyboard.type("1.15");
    await page.keyboard.press("Enter");
    await expect(page.getByRole("status")).toHaveText("The money has been reserved.");
    expect(ledger.posts[0].body).toEqual({ reference: "KEYS", amountMinor: 115 });
    await expect(page.getByLabel("Reference")).toBeFocused();
  });

  test("says when the transaction already existed", async ({ page, ledger }) => {
    ledger.add("OLD", 20_000, "Committed");
    await page.goto("/");
    await submit(page, "OLD", "200");
    await expect(page.getByRole("status")).toContainText("already existed");
    await expect(row(page, "OLD")).toContainText("Committed");
    await expectBalances(page, "€800.00", "€0.00", "€800.00");
  });

  for (const [name, reference, amount, message] of [
    ["an empty reference", "", "5", "Enter a reference."],
    ["a space in the reference", "TX 1", "5", "without spaces"],
    ["a trailing space in the reference", "TX-1 ", "5", "without spaces"],
    ["a reference of only dots", "..", "5", "Use only letters"],
    ["an overlong reference", "x".repeat(101), "5", "at most 100 characters"],
    ["an empty amount", "TX-1", "", "Enter an amount."],
    ["zero", "TX-1", "0", "above zero"],
    ["a comma", "TX-1", "1,000", "Do not use commas"],
    ["three decimals", "TX-1", "1.234", "at most two decimals"],
  ] as const) {
    test(`refuses ${name} without sending anything`, async ({ page, ledger }) => {
      await page.goto("/");
      await submit(page, reference, amount);
      await expect(alert(page, message)).toBeVisible();
      await expect(page.getByLabel("Reference")).toHaveValue(reference);
      await expect(page.getByLabel("Amount")).toHaveValue(amount);
      expect(ledger.posts).toEqual([]);
    });
  }

  test("explains insufficient funds and keeps the input", async ({ page, ledger: _ }) => {
    await page.goto("/");
    await submit(page, "BIG", "1000.01");
    await expect(alert(page, "Not enough money")).toBeVisible();
    await expect(page.getByLabel("Reference")).toHaveValue("BIG");
    await expect(page.getByLabel("Amount")).toHaveValue("1000.01");
    await expectBalances(page, "€1,000.00", "€0.00", "€1,000.00");
  });
});

test.describe("completing a suspense", () => {
  test("commits", async ({ page, ledger }) => {
    ledger.add("TX-001", 20_000);
    await page.goto("/");
    await row(page, "TX-001").getByRole("button", { name: "Commit", exact: true }).click();
    await expect(row(page, "TX-001").getByText("Committed", { exact: true })).toBeVisible();
    await expect(row(page, "TX-001").getByRole("button")).toHaveCount(0);
    await expect(page.getByRole("status")).toHaveText("The reservation has been spent.");
    await expectBalances(page, "€800.00", "€0.00", "€800.00");
  });

  test("unwinds", async ({ page, ledger }) => {
    ledger.add("TX-001", 20_000);
    await page.goto("/");
    await row(page, "TX-001").getByRole("button", { name: "Unwind", exact: true }).click();
    await expect(row(page, "TX-001").getByText("Unwound", { exact: true })).toBeVisible();
    await expect(row(page, "TX-001").getByRole("button")).toHaveCount(0);
    await expect(page.getByRole("status")).toHaveText("The reservation has been released.");
    await expectBalances(page, "€1,000.00", "€0.00", "€1,000.00");
  });

  test("sends one request for a double click, and disables every operation meanwhile", async ({ page, ledger }) => {
    ledger.add("TX-001", 20_000);
    ledger.add("TX-002", 100);
    await page.goto("/");
    let release = () => {};
    const held = new Promise<void>((resolve) => (release = resolve));
    ledger.override = async (request) => {
      if (request.method() === "POST") await held;
      return undefined;
    };
    await row(page, "TX-001").getByRole("button", { name: "Commit" }).dblclick();
    for (const button of await page.getByRole("button").all()) await expect(button).toBeDisabled();
    release();
    await expect(row(page, "TX-001")).toContainText("Committed");
    await expect(row(page, "TX-002").getByRole("button", { name: "Commit" })).toBeEnabled();
    expect(ledger.posts).toHaveLength(1);
  });

  test("shows the real status when it was completed in another window", async ({ page, ledger }) => {
    ledger.add("TX-001", 20_000);
    await page.goto("/");
    await expect(row(page, "TX-001")).toBeVisible();
    ledger.complete("TX-001", "Committed");
    await row(page, "TX-001").getByRole("button", { name: "Unwind" }).click();
    await expect(alert(page, "already committed")).toBeVisible();
    await expect(row(page, "TX-001").getByText("Committed", { exact: true })).toBeVisible();
    await expectBalances(page, "€800.00", "€0.00", "€800.00");
  });
});

test.describe("messages", () => {
  const rejections: [number, ErrorCode, string][] = [
    [400, "invalid_request", "could not read"],
    [400, "invalid_reference", "does not accept this reference"],
    [400, "invalid_amount", "does not accept this amount"],
    [404, "unknown_reference", "no transaction with this reference"],
    [409, "reference_conflict", "different amount"],
    [409, "insufficient_funds", "Not enough money"],
    [409, "already_committed", "already committed"],
    [409, "already_unwound", "already unwound"],
    [503, "ledger_unavailable", "Trying again is safe"],
    [500, "internal_error", "Trying again is safe"],
  ];
  const failures: [string, () => { status: number; body: unknown } | "disconnect", string][] = [
    ...rejections.map(([status, code, text]) => [code, () => problem(status, code), text] as [string, () => ReturnType<typeof problem>, string]),
    ["a plain 500 from the proxy", () => ({ status: 500, body: "Internal Server Error" }), "Trying again is safe"],
    ["an unknown code", () => ({ status: 418, body: { code: "new_code" } }), "Trying again is safe"],
    ["a broken connection", () => "disconnect", "Trying again is safe"],
  ];
  for (const [name, failure, text] of failures) {
    test(`explains ${name}`, async ({ page, ledger }) => {
      ledger.override = (request) => (request.method() === "POST" ? failure() : undefined);
      await page.goto("/");
      await submit(page, "TX-001", "5");
      await expect(alert(page, text)).toBeVisible();
      await expect(page.getByText("Internal title")).toHaveCount(0);
      await expect(page.getByLabel("Reference")).toHaveValue("TX-001");

      ledger.override = undefined;
      await page.getByRole("button", { name: "Create suspense" }).click();
      await expect(page.getByRole("status")).toHaveText("The money has been reserved.");
      await expect(alert(page, text)).toHaveCount(0);
    });
  }
});
