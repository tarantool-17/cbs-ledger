# Proposal

## Why

The ledger is correct while everything runs normally. This change makes it behave well when things go wrong, proves that no confirmed operation is lost in a crash, and measures whether it is fast enough.

## What Changes

- Return the contract's 503 `ledger_unavailable` when the database cannot be reached, stops answering, or drops the connection before confirming an operation.
- Limit how long a request waits for the database, so an unresponsive database cannot hang the API.
- Log every financial operation as one JSON line with its outcome, whether accepted, rejected or failed.
- Remove log noise, including the harmless errors shown on a first start.
- Add a check script that crashes the API and the database under load, then verifies that every confirmed operation is still there.
- Add a load check with 1,000 transactions and 10 concurrent requests, which fails above the agreed 200 ms target.
- Add `WHERE id = 1` to the locking query, so it is obvious that one row is locked.

**Out of scope:** metrics, tracing or alerting tools; automatic retries on the server; anything in `frontend/`; CI. If the load check misses the target, performance work gets its own decision before anything is built.

## Capabilities

### New Capabilities

- `service-reliability`: how the service behaves during outages and crashes, how fast it responds, and what it logs.

### Modified Capabilities

None. The contract already defines the 503 response.

## Impact

- Code: `backend/`, plus the database connection settings of the `api` service in `compose.yaml`.
- Container logs change from plain text to JSON lines.
- No new dependencies in the application.
