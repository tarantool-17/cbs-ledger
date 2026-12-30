# Design

## Context

`frontend/` is a Next.js 16 app with a title page. It forwards `/api/*` on port 3000 to the API. If the API is unreachable, that forwarding returns a plain 500 instead of our error format. The brief fixes the visible labels, because automated browser tests look for them.

## Goals / Non-Goals

**Goals:**
- The page never shows a state it made up. Everything displayed comes from the API.
- Labels and roles that browser tests and screen readers can find easily.

**Non-Goals:**
- Live updates. Changes made elsewhere appear when the window becomes active, or after an operation.
- A component library or design system.

## Decisions

**One client-side page with plain `fetch`.** The page is a form and two lists. A data-fetching library would add a dependency for one reload function. Loading on the server was considered, but every operation has to reload in the browser anyway.

**Reload instead of updating locally.** After each operation the page fetches balances and transactions again, so the screen cannot drift from the backend. Reloads are numbered, and an older answer never replaces a newer one.

**Generate types, and commit them.** `openapi-typescript` creates `lib/api-types.ts` from the contract. The file is committed because the Docker build only sees `frontend/`. The test command regenerates it and fails if it differs.

**Convert euros to cents as text.** The input is matched against digits with up to two decimals, then joined and padded. Floating point would turn some amounts, such as 1.15, into fractions of a cent.

**Check input in the page as well as in the API.** This gives immediate, specific messages. Funds and duplicate references are left to the API, which is the only place that knows.

**Messages follow the error `code`.** Each code has its own text. Anything without a known code, including the forwarding error and timeouts, counts as "could not be confirmed, safe to try again", which is true for every operation.

**A real table, with exact button names.** The buttons are called exactly `Commit` and `Unwind`, and refer to their row's reference through a description. Adding the reference to the name would break tests that look for the exact label.

**No built-in browser validation bubbles.** They look different in each browser and cannot be found in the page. Messages are shown next to the field instead.

**SpotlightCard from React Bits for the balance cards.** It is copied in with its licence (MIT with Commons Clause, which allows use inside an app), needs no packages and respects reduced motion. Components that animate the figures themselves were rejected, because they would briefly show amounts that were never real.

**Otherwise plain CSS**, following the system's light or dark setting, and usable on a phone.

**Browser tests with a simulated API.** Playwright intercepts `/api/*` and answers from a small in-memory ledger that uses the generated types. This makes outages, slow answers and changes from another window easy to create. The production build is what gets tested. `frontend/test.sh` runs it all in containers and writes `test-results/frontend.xml`.

## Risks / Trade-offs

- [The simulated API could differ from the real one] → `integration-delivery` runs the main flows against the real stack.
- [The Playwright image is large, about 2 GB] → It is needed only for tests, never to run the app.
- [Two tabs can briefly show different states] → The API still decides every operation, and the page reloads when it becomes active.
