// Load and crash checks for the ledger API. Run by ../check.sh.
// "load":  1,000 recorded transactions, 10 concurrent requests, 95th percentile below TARGET_MS.
// "crash": constant load until SIGHUP, then checks that every confirmed operation is still there.

const API = process.env.API;
const TARGET_MS = Number(process.env.TARGET_MS);
const CLIENTS = 10;
const INITIAL_MINOR = 100_000;

async function call(method, path, body) {
  const response = await fetch(API + path, {
    method,
    headers: body && { "Content-Type": "application/json" },
    body: body && JSON.stringify(body),
    signal: AbortSignal.timeout(20_000),
  });
  return { status: response.status, body: await response.json() };
}

const create = (reference) => call("POST", "/api/suspenses", { reference, amountMinor: 1 });
const complete = (reference, action) => call("POST", `/api/suspenses/${reference}/${action}`);

const together = (work) => Promise.all(Array.from({ length: CLIENTS }, (_, i) => work(i)));

function fail(message) {
  console.error(`FAILED: ${message}`);
  process.exitCode = 1;
}

async function waitUntilHealthy() {
  for (let i = 0; i < 120; i++) {
    const ok = await fetch(`${API}/health`, { signal: AbortSignal.timeout(2_000) }).then((r) => r.ok, () => false);
    if (ok) return;
    await new Promise((resolve) => setTimeout(resolve, 250));
  }
  throw new Error("The API did not become healthy within 30 seconds.");
}

async function checkBalances() {
  const { body: ledger } = await call("GET", "/api/ledger");
  const { body: transactions } = await call("GET", "/api/suspenses");
  const total = (status) => transactions.filter((t) => t.status === status).reduce((sum, t) => sum + t.amountMinor, 0);
  const booked = INITIAL_MINOR - total("Committed");
  const reserved = total("Suspense");
  if (ledger.bookedMinor !== booked || ledger.reservedMinor !== reserved || ledger.availableMinor !== booked - reserved)
    fail(`balances ${JSON.stringify(ledger)} do not match the transactions (booked ${booked}, reserved ${reserved})`);
  return transactions;
}

async function load() {
  const times = {};
  const run = async (jobs) => {
    await together(async () => {
      for (let job; (job = jobs.pop()); ) {
        const [kind, expected, request] = job;
        const start = performance.now();
        const { status } = await request();
        (times[kind] ??= []).push(performance.now() - start);
        if (status !== expected) fail(`${kind} returned ${status}`);
      }
    });
  };

  const references = Array.from({ length: 1000 }, (_, i) => `LOAD-${i}`);
  await run(references.map((r) => ["create", 201, () => create(r)]));

  const mixed = references.flatMap((r, i) => [
    ["replay", 200, () => create(r)],
    i % 2 ? ["commit", 200, () => complete(r, "commit")] : ["unwind", 200, () => complete(r, "unwind")],
    i % 2 ? ["ledger", 200, () => call("GET", "/api/ledger")] : ["list", 200, () => call("GET", "/api/suspenses")],
  ]);
  for (let i = mixed.length - 1; i > 0; i--) {
    const j = Math.floor(Math.random() * (i + 1));
    [mixed[i], mixed[j]] = [mixed[j], mixed[i]];
  }
  await run(mixed);

  console.log(`Load: 1,000 transactions, ${CLIENTS} concurrent requests, target p95 < ${TARGET_MS} ms`);
  console.log("request   count   p50 ms   p95 ms   max ms");
  for (const [kind, values] of Object.entries(times)) {
    values.sort((a, b) => a - b);
    const at = (p) => values[Math.ceil(values.length * p) - 1];
    console.log(kind.padEnd(8), ...[values.length, at(0.5).toFixed(1), at(0.95).toFixed(1), at(1).toFixed(1)].map((v) => String(v).padStart(8)));
    if (at(0.95) >= TARGET_MS) fail(`${kind} p95 is ${at(0.95).toFixed(1)} ms`);
  }
  const transactions = await checkBalances();
  if (transactions.length !== 1000) fail(`expected 1,000 transactions, found ${transactions.length}`);
}

async function crash() {
  let running = true;
  process.on("SIGHUP", () => (running = false));

  const confirmed = new Map(); // reference -> last confirmed status
  const unconfirmed = []; // operations whose outcome the client never learned

  const attempt = async (reference, status, request) => {
    try {
      const response = await request();
      if (response.status === 200 || response.status === 201) {
        confirmed.set(reference, status);
        return true;
      }
      if (response.status !== 503) fail(`${reference} returned ${response.status}`);
    } catch {
      // Connection refused or cut.
    }
    unconfirmed.push({ reference, status, request });
    await new Promise((resolve) => setTimeout(resolve, 50));
    return false;
  };

  console.log("Crash: load started");
  await together(async (client) => {
    for (let i = 0; running; i++) {
      const reference = `CRASH-${client}-${i}`;
      if (!(await attempt(reference, "Suspense", () => create(reference)))) continue;
      if (i % 3 === 1) await attempt(reference, "Committed", () => complete(reference, "commit"));
      if (i % 3 === 2) await attempt(reference, "Unwound", () => complete(reference, "unwind"));
    }
  });
  await waitUntilHealthy();

  const stored = new Map((await checkBalances()).map((t) => [t.reference, t.status]));
  const unknownOutcome = new Map(unconfirmed.map((u) => [u.reference, u.status]));
  for (const [reference, status] of confirmed) {
    const actual = stored.get(reference);
    if (actual !== status && actual !== unknownOutcome.get(reference))
      fail(`${reference} was confirmed as ${status} but is ${actual ?? "missing"}`);
    if (actual === undefined) fail(`${reference} was confirmed but is missing`);
  }
  for (const reference of stored.keys())
    if (!confirmed.has(reference) && !unknownOutcome.has(reference)) fail(`${reference} was never requested`);

  for (const { reference, status, request } of unconfirmed) {
    const { status: http, body } = await request();
    if (http >= 300 || body.status !== status) fail(`repeating ${reference} gave ${http} ${body.status ?? body.code}`);
  }
  await checkBalances();

  if (confirmed.size === 0 || unconfirmed.length === 0) fail("the crashes did not hit any running requests");
  console.log(`Crash: ${confirmed.size} transactions confirmed, ${unconfirmed.length} interrupted operations repeated`);
}

await waitUntilHealthy();
await { load, crash }[process.argv[2]]();
console.log(process.exitCode ? "FAILED" : "PASSED");
