import { expect, type Page } from "@playwright/test";

const API = process.env.API_URL;

type Ledger = { currency: string; bookedMinor: number; reservedMinor: number; availableMinor: number };
type Transaction = { reference: string; amountMinor: number; status: string };
export type State = { ledger: Ledger; transactions: Transaction[] };

/** Reads the state directly from the API on port 8080, not through the web app. */
export async function apiState(): Promise<State> {
  const get = async (path: string) => (await fetch(API + path)).json();
  return { ledger: await get("/api/ledger"), transactions: await get("/api/suspenses") };
}

const euros = (minor: number) => new Intl.NumberFormat("en-IE", { style: "currency", currency: "EUR" }).format(minor / 100);

export const balance = (page: Page, name: string) => page.getByRole("group", { name: `${name} balance` });

export const row = (page: Page, reference: string) =>
  page.getByRole("row").filter({ has: page.getByRole("rowheader", { name: reference, exact: true }) });

export async function create(page: Page, reference: string, amount: string) {
  await page.getByLabel("Reference").fill(reference);
  await page.getByLabel("Amount").fill(amount);
  await page.getByRole("button", { name: "Create suspense" }).click();
}

export const act = (page: Page, reference: string, action: "Commit" | "Unwind") =>
  row(page, reference).getByRole("button", { name: action, exact: true }).click();

/** Everything the page shows must equal what the API returns. */
export async function expectPageMatchesApi(page: Page): Promise<State> {
  const state = await apiState();
  await expect(balance(page, "Booked")).toContainText(euros(state.ledger.bookedMinor));
  await expect(balance(page, "Reserved")).toContainText(euros(state.ledger.reservedMinor));
  await expect(balance(page, "Available")).toContainText(euros(state.ledger.availableMinor));
  await expect(page.getByRole("rowheader")).toHaveText(state.transactions.map((t) => t.reference));
  for (const t of state.transactions) {
    await expect(row(page, t.reference)).toContainText(euros(t.amountMinor));
    await expect(row(page, t.reference).getByText(t.status, { exact: true })).toBeVisible();
    await expect(row(page, t.reference).getByRole("button")).toHaveCount(t.status === "Suspense" ? 2 : 0);
  }
  return state;
}
