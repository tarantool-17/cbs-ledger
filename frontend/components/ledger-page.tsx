"use client";

import { type CSSProperties, type FormEvent, useCallback, useEffect, useRef, useState } from "react";
import {
  checkReference,
  completeSuspense,
  createSuspense,
  type LedgerState,
  loadState,
  type Outcome,
  type Transaction,
} from "@/lib/api";
import { formatEuros, parseEuros } from "@/lib/money";
import SpotlightCard from "./spotlight-card/SpotlightCard";

type Message = { kind: "success" | "error"; text: string };
type FieldErrors = { reference?: string; amount?: string };

export function LedgerPage() {
  const [state, setState] = useState<LedgerState | null>(null);
  const [loadFailed, setLoadFailed] = useState(false);
  const [busy, setBusy] = useState(false);
  const [message, setMessage] = useState<Message | null>(null);
  const [changed, setChanged] = useState<string | null>(null);
  const running = useRef(false);
  const latestLoad = useRef(0);
  const messages = useRef<HTMLDivElement>(null);

  const reload = useCallback(async () => {
    const load = ++latestLoad.current;
    const result = await loadState().catch(() => null);
    if (load !== latestLoad.current) return; // a newer reload has started, so this answer may be outdated
    if (result) setState(result);
    setLoadFailed(result === null);
  }, []);

  useEffect(() => {
    const onActive = () => {
      if (document.visibilityState === "visible") void reload();
    };
    void reload();
    window.addEventListener("focus", onActive);
    document.addEventListener("visibilitychange", onActive);
    return () => {
      window.removeEventListener("focus", onActive);
      document.removeEventListener("visibilitychange", onActive);
    };
  }, [reload]);

  /** Runs one operation at a time, then shows what the backend says, whether or not it succeeded. */
  async function run(operation: () => Promise<Outcome>, describe: (created: boolean) => string) {
    if (running.current) return false;
    running.current = true;
    setBusy(true);
    setMessage(null);
    const outcome = await operation();
    if (!outcome.ok) setMessage({ kind: "error", text: outcome.message });
    await reload();
    if (outcome.ok) {
      setChanged(outcome.transaction.reference);
      setMessage({ kind: "success", text: describe(outcome.created) });
    }
    running.current = false;
    setBusy(false);
    return outcome.ok;
  }

  // Messages leave out the reference and status, so that each appears only once on the page: in its table row.
  const create = (reference: string, amountMinor: number) =>
    run(
      () => createSuspense(reference, amountMinor),
      (created) =>
        created ? "The money has been reserved." : "This transaction already existed, so nothing was changed. Its row shows the current status.",
    );

  async function complete(reference: string, action: "commit" | "unwind") {
    await run(
      () => completeSuspense(reference, action),
      () => (action === "commit" ? "The reservation has been spent." : "The reservation has been released."),
    );
    // The button that had the focus may be gone.
    messages.current?.focus({ preventScroll: true });
  }

  return (
    <main>
      <h1>Simplified Ledger</h1>

      {loadFailed && (
        <div className="notice" role="alert">
          <p>
            {state
              ? "The latest figures could not be loaded. What you see may be out of date."
              : "The ledger could not be loaded."}
          </p>
          <button type="button" className="secondary" onClick={() => void reload()}>
            Try again
          </button>
        </div>
      )}

      <section className="balances" aria-label="Balances" aria-busy={state === null && !loadFailed}>
        <Balance id="booked" label="Booked balance" minor={state?.ledger.bookedMinor} />
        <Balance id="reserved" label="Reserved balance" minor={state?.ledger.reservedMinor} />
        <Balance id="available" label="Available balance" minor={state?.ledger.availableMinor} />
      </section>

      <CreateForm busy={busy} onCreate={create} />

      <section aria-labelledby="transactions-title">
        <h2 id="transactions-title">Transactions</h2>
        {state === null ? (
          <p className="muted">{loadFailed ? "Not available." : "Loading…"}</p>
        ) : state.transactions.length === 0 ? (
          <p className="muted">There are no transactions yet.</p>
        ) : (
          <TransactionTable transactions={state.transactions} busy={busy} changed={changed} onComplete={complete} />
        )}
      </section>

      <div className="messages" ref={messages} tabIndex={-1}>
        <div role="status">{message?.kind === "success" && <p className="message success">{message.text}</p>}</div>
        <div role="alert">{message?.kind === "error" && <p className="message error">{message.text}</p>}</div>
      </div>
    </main>
  );
}

const cardColors = {
  "--spotlight-card-surface": "var(--surface)",
  "--spotlight-card-border": "var(--border)",
  "--spotlight-card-shadow": "var(--shadow)",
} as CSSProperties;

function Balance({ id, label, minor }: { id: string; label: string; minor?: number }) {
  return (
    <SpotlightCard
      className={`balance ${id}`}
      role="group"
      aria-labelledby={`${id}-label`}
      spotlightColor="var(--accent)"
      style={cardColors}
    >
      <p className="balance-label" id={`${id}-label`}>
        {label}
      </p>
      <p className="balance-value">{minor === undefined ? "–" : formatEuros(minor)}</p>
    </SpotlightCard>
  );
}

function CreateForm({ busy, onCreate }: { busy: boolean; onCreate: (reference: string, minor: number) => Promise<boolean> }) {
  const [reference, setReference] = useState("");
  const [amount, setAmount] = useState("");
  const [errors, setErrors] = useState<FieldErrors>({});
  const referenceInput = useRef<HTMLInputElement>(null);
  const amountInput = useRef<HTMLInputElement>(null);

  async function submit(event: FormEvent) {
    event.preventDefault();
    const parsed = parseEuros(amount);
    const found: FieldErrors = { reference: checkReference(reference), amount: parsed.error };
    setErrors(found);
    if (found.reference) return referenceInput.current?.focus();
    if (parsed.minor === undefined) return amountInput.current?.focus();

    if (await onCreate(reference, parsed.minor)) {
      setReference("");
      setAmount("");
      referenceInput.current?.focus();
    }
  }

  return (
    <section aria-labelledby="create-title">
      <h2 id="create-title">Reserve money</h2>
      <form onSubmit={submit} noValidate>
        <div className="field">
          <label htmlFor="reference">Reference</label>
          <input
            id="reference"
            ref={referenceInput}
            value={reference}
            onChange={(e) => setReference(e.target.value)}
            placeholder="TX-001"
            autoComplete="off"
            autoCapitalize="off"
            spellCheck={false}
            aria-invalid={errors.reference !== undefined}
            aria-describedby="reference-error"
          />
          <p className="field-error" id="reference-error" role="alert">
            {errors.reference}
          </p>
        </div>
        <div className="field">
          <label htmlFor="amount">Amount</label>
          <div className="euro-input">
            <span aria-hidden="true">€</span>
            <input
              id="amount"
              ref={amountInput}
              value={amount}
              onChange={(e) => setAmount(e.target.value)}
              placeholder="200.00"
              inputMode="decimal"
              autoComplete="off"
              aria-invalid={errors.amount !== undefined}
              aria-describedby="amount-error"
            />
          </div>
          <p className="field-error" id="amount-error" role="alert">
            {errors.amount}
          </p>
        </div>
        <button type="submit" className="primary" disabled={busy}>
          Create suspense
        </button>
      </form>
    </section>
  );
}

const time = new Intl.DateTimeFormat("en-IE", { dateStyle: "medium", timeStyle: "short" });

function TransactionTable({
  transactions,
  busy,
  changed,
  onComplete,
}: {
  transactions: Transaction[];
  busy: boolean;
  changed: string | null;
  onComplete: (reference: string, action: "commit" | "unwind") => void;
}) {
  return (
    <div className="table-scroll">
      <table>
        <thead>
          <tr>
            <th scope="col">Reference</th>
            <th scope="col" className="number">
              Amount
            </th>
            <th scope="col">Status</th>
            <th scope="col" className="created">
              Created
            </th>
            <th scope="col">Actions</th>
          </tr>
        </thead>
        <tbody>
          {transactions.map((t) => (
            // The status is part of the key, so the highlight plays again when it changes.
            <tr key={`${t.reference}:${t.status}`} className={t.reference === changed ? "changed" : undefined}>
              <th scope="row" id={`tx-${t.reference}`}>
                {t.reference}
              </th>
              <td className="number">{formatEuros(t.amountMinor)}</td>
              <td>
                <span className={`status ${t.status.toLowerCase()}`}>{t.status}</span>
              </td>
              <td className="created">
                <time dateTime={t.createdAt}>{time.format(new Date(t.createdAt))}</time>
              </td>
              <td className="actions">
                {t.status === "Suspense" &&
                  (["commit", "unwind"] as const).map((action) => (
                    <button
                      key={action}
                      type="button"
                      className="secondary"
                      disabled={busy}
                      aria-describedby={`tx-${t.reference}`}
                      onClick={() => onComplete(t.reference, action)}
                    >
                      {action === "commit" ? "Commit" : "Unwind"}
                    </button>
                  ))}
              </td>
            </tr>
          ))}
        </tbody>
      </table>
    </div>
  );
}
