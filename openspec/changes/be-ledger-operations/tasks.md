# Tasks

## 1. Test setup

- [ ] 1.1 Create `backend/Ledger.Api.Tests` with a fixture that starts the API over HTTP with its own database per test; verify a health check test passes
- [ ] 1.2 Validate every response in the test client against `contracts/openapi.yaml` (status, content type, body); verify a deliberately wrong response fails
- [ ] 1.3 Add `backend/test.sh` with a throwaway PostgreSQL and TRX output, and document it in `backend/README.md`; verify it runs from a clean state, writes the report, and fails when a test fails

## 2. Storage

- [ ] 2.1 Add the entities, context, constraints and first migration with the seeded ledger, applied at startup; verify tests cover the initial balance and that a second start changes nothing
- [ ] 2.2 Test the constraints with direct SQL; verify each invalid write from the spec is rejected

## 3. Reading

- [ ] 3.1 Implement `GET /api/ledger` and `GET /api/suspenses`; verify tests cover the initial ledger, the empty list and newest-first order
- [ ] 3.2 Return `internal_error` for unexpected failures; verify a forced failure returns the contract's error body with no internal details

## 4. Creating

- [ ] 4.1 Implement body, reference and amount validation; verify tests cover every invalid case in the contract spec, plus a trailing line break, broken Unicode and an oversized body
- [ ] 4.2 Implement creation with the ledger lock, replay, conflict and funds checks; verify tests cover each outcome, including replays after completion and with too little money available

## 5. Completing

- [ ] 5.1 Implement commit and unwind; verify tests cover balances, replays, unknown and invalid references, and both incompatible final states

## 6. Integrity

- [ ] 6.1 Test the three concurrency scenarios, repeated many times, comparing stored balances with the suspenses each time; verify they pass, and that they fail with the lock temporarily removed
- [ ] 6.2 Test that a failure part-way through keeps nothing; verify balances and history are unchanged

## 7. Integration checks

- [ ] 7.1 Run the brief's €200 example, for both commit and unwind, against the Compose stack on ports 8080 and 3000; verify balances match the brief
- [ ] 7.2 Verify transactions survive `docker compose down` and a new start, and that `down -v` returns to €1,000.00

## Workflow follow-up

- Open a pull request and wait for approval before merging with a merge commit.
- Archive the change after the merge.
