import type { components } from "./api-types";

export type Ledger = components["schemas"]["Ledger"];
export type Transaction = components["schemas"]["Transaction"];
export type ErrorCode = components["schemas"]["ErrorCode"];

export type LedgerState = { ledger: Ledger; transactions: Transaction[] };
export type Outcome = { ok: true; transaction: Transaction; created: boolean } | { ok: false; message: string };

const TIMEOUT_MS = 20_000;

// True for every operation, because the API treats a repeated request as a replay.
const UNCONFIRMED = "The ledger could not confirm this operation. Trying again is safe: it will not be applied twice.";

const MESSAGES: Record<ErrorCode, string> = {
  invalid_request: "The ledger could not read this request.",
  invalid_reference: "The ledger does not accept this reference.",
  invalid_amount: "The ledger does not accept this amount.",
  unknown_reference: "There is no transaction with this reference.",
  reference_conflict: "This reference is already used with a different amount. Choose another reference.",
  insufficient_funds: "Not enough money is available for this amount.",
  already_committed: "This transaction was already committed, so it can no longer be unwound.",
  already_unwound: "This transaction was already unwound, so it can no longer be committed.",
  ledger_unavailable: UNCONFIRMED,
  internal_error: UNCONFIRMED,
};

async function get<T>(path: string): Promise<T> {
  const response = await fetch(path, { cache: "no-store", signal: AbortSignal.timeout(TIMEOUT_MS) });
  if (!response.ok) throw new Error(`${path} returned ${response.status}`);
  return response.json();
}

export async function loadState(): Promise<LedgerState> {
  const [ledger, transactions] = await Promise.all([get<Ledger>("/api/ledger"), get<Transaction[]>("/api/suspenses")]);
  return { ledger, transactions };
}

async function post(path: string, body?: components["schemas"]["CreateSuspense"]): Promise<Outcome> {
  try {
    const response = await fetch(path, {
      method: "POST",
      headers: body && { "Content-Type": "application/json" },
      body: body && JSON.stringify(body),
      signal: AbortSignal.timeout(TIMEOUT_MS),
    });
    const content = await response.json();
    if (response.ok) return { ok: true, transaction: content, created: response.status === 201 };
    return { ok: false, message: MESSAGES[content.code as ErrorCode] ?? UNCONFIRMED };
  } catch {
    // No answer, a timeout, or an answer that is not JSON, such as the proxy's own error page.
    return { ok: false, message: UNCONFIRMED };
  }
}

export const createSuspense = (reference: string, amountMinor: number) => post("/api/suspenses", { reference, amountMinor });

export const completeSuspense = (reference: string, action: "commit" | "unwind") =>
  post(`/api/suspenses/${encodeURIComponent(reference)}/${action}`);

/** The contract's rule for references. Returns a message when the reference is not allowed. */
export function checkReference(reference: string): string | undefined {
  if (reference === "") return "Enter a reference.";
  if (reference.length > 100) return "Use at most 100 characters.";
  if (!/^[A-Za-z0-9._~-]+$/.test(reference) || reference === "." || reference === "..")
    return "Use only letters, digits and . _ ~ - without spaces.";
}
