import { type Page, type Request, test as base } from "@playwright/test";
import type { ErrorCode, Ledger, Transaction } from "../lib/api";

type Answer = { status: number; body: unknown };

/** A small in-memory ledger that answers the page's /api requests, using the types generated from the contract. */
export class FakeLedger {
  booked = 100_000;
  transactions: Transaction[] = [];
  posts: { path: string; body: unknown }[] = [];
  /** Replaces the answer to matching requests. Return undefined to answer normally. */
  override?: (request: Request, path: string) => Promise<Answer | "disconnect" | undefined> | Answer | "disconnect" | undefined;

  async attach(page: Page) {
    await page.route("**/api/**", async (route) => {
      const request = route.request();
      const path = new URL(request.url()).pathname;
      if (request.method() === "POST") this.posts.push({ path, body: request.postDataJSON() });

      const answer = (await this.override?.(request, path)) ?? this.answer(request, path);
      if (answer === "disconnect") return route.abort("connectionrefused");
      const text = typeof answer.body === "string";
      await route.fulfill({
        status: answer.status,
        contentType: text ? "text/plain" : "application/json",
        body: text ? (answer.body as string) : JSON.stringify(answer.body),
      });
    });
  }

  get ledger(): Ledger {
    const reserved = this.transactions.filter((t) => t.status === "Suspense").reduce((sum, t) => sum + t.amountMinor, 0);
    return { currency: "EUR", bookedMinor: this.booked, reservedMinor: reserved, availableMinor: this.booked - reserved };
  }

  add(reference: string, amountMinor: number, status: Transaction["status"] = "Suspense"): Transaction {
    const now = new Date().toISOString();
    const transaction = { reference, amountMinor, status, createdAt: now, completedAt: status === "Suspense" ? null : now };
    if (status === "Committed") this.booked -= amountMinor;
    this.transactions.unshift(transaction);
    return transaction;
  }

  complete(reference: string, status: "Committed" | "Unwound"): Answer {
    const t = this.transactions.find((x) => x.reference === reference);
    if (!t) return problem(404, "unknown_reference");
    if (t.status === status) return { status: 200, body: t };
    if (t.status !== "Suspense") return problem(409, t.status === "Committed" ? "already_committed" : "already_unwound");
    t.status = status;
    t.completedAt = new Date().toISOString();
    if (status === "Committed") this.booked -= t.amountMinor;
    return { status: 200, body: t };
  }

  private answer(request: Request, path: string): Answer {
    if (path === "/api/ledger") return { status: 200, body: this.ledger };
    if (request.method() === "GET") return { status: 200, body: this.transactions };

    const [, , , reference, action] = path.split("/");
    if (action) return this.complete(decodeURIComponent(reference), action === "commit" ? "Committed" : "Unwound");

    const { reference: created, amountMinor } = request.postDataJSON();
    const existing = this.transactions.find((t) => t.reference === created);
    if (existing) return existing.amountMinor === amountMinor ? { status: 200, body: existing } : problem(409, "reference_conflict");
    if (amountMinor > this.ledger.availableMinor) return problem(409, "insufficient_funds");
    return { status: 201, body: this.add(created, amountMinor) };
  }
}

export function problem(status: number, code: ErrorCode): Answer {
  return { status, body: { title: "Internal title that must not be shown", status, code } };
}

export const test = base.extend<{ ledger: FakeLedger }>({
  ledger: async ({ page }, use) => {
    const ledger = new FakeLedger();
    await ledger.attach(page);
    await use(ledger);
  },
});

export { expect } from "@playwright/test";
