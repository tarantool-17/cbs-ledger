# Proposal

## Why

The contract is agreed but no ledger endpoint works yet. This change delivers the core of the exercise: a ledger that stays correct under replays, competing requests and restarts.

## What Changes

- Store the ledger and its transactions in PostgreSQL. The €1,000.00 starting balance is created once, with the tables.
- Implement the five endpoints as defined in `contracts/openapi.yaml`.
- Process financial operations one at a time, so competing requests cannot break the rules.
- Add database constraints that reject negative balances, duplicate references and invalid states, even if the code has a bug.
- Add API tests on real PostgreSQL, run in containers with one command, producing a TRX report. Every tested response is checked against the contract.

**Out of scope:** the 503 response during a database outage, operation logs, and crash and load checks (`be-reliability`); anything in `frontend/`; the repository-wide test command and CI (`integration-delivery`).

## Capabilities

### New Capabilities

- `ledger-operations`: how reserving, committing and unwinding money affects balances and history, including replays, competing requests and rejections.

### Modified Capabilities

- `application-stack`: a clean reset now starts with the initial ledger instead of an empty database.

## Impact

- Code: `backend/` only. The contract does not change.
- New dependencies: the EF Core provider for PostgreSQL, and test-only packages.
- The API creates or updates its tables at startup, before it accepts requests.
