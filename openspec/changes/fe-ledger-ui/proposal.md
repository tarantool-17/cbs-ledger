# Proposal

## Why

The API is complete, but the web app only shows a title. Users need to see the ledger, reserve money and complete or release reservations in the browser, with clear messages when something is refused.

## What Changes

- Show the booked, reserved and available balances in euros (FR-01).
- Add a form that creates a suspense from a reference and a euro amount (FR-02).
- List all transactions with amount, status and, for active ones, Commit and Unwind buttons (FR-03, FR-04).
- Explain every rejection in plain language, and reload the real state after each operation (FR-05).
- Generate TypeScript types from `contracts/openapi.yaml`.
- Style the page, using the SpotlightCard component from React Bits for the balances.
- Add browser tests against a simulated API, run in containers with one command, producing a JUnit report.

**Out of scope:** tests against the real API and the repository-wide test command (`integration-delivery`), live updates between browsers, sorting, filtering, paging, translations and any backend change.

## Capabilities

### New Capabilities

- `ledger-web`: what the user sees and can do in the browser, and how the page behaves when requests are refused or fail.

### Modified Capabilities

None.

## Impact

- Code: `frontend/` only. The contract and `compose.yaml` do not change.
- New dependencies are for development only: Playwright and a type generator. The running app gains none; SpotlightCard is copied into the repository with its licence.
