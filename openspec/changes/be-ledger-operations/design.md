# Design

## Context

`backend/Ledger.Api` currently has one endpoint, `/health`, and an Npgsql data source. The contract and status codes are fixed in `contracts/openapi.yaml`. One API instance runs against one PostgreSQL 17 database.

## Goals / Non-Goals

**Goals:**
- Correctness that is easy to follow: one place where money moves, and one way of locking.
- Tests that would fail if the locking were removed.

**Non-Goals:**
- Parallel writes. There is one ledger, so writes have to wait for each other anyway.
- Several API instances. The locking would support it, but startup migration is not designed for it.

## Decisions

**Two tables.** `ledger` has a single row holding booked and reserved; available is always calculated. `suspenses` has an increasing ID, reference, amount, status and timestamps. Calculating balances from all suspenses each time would remove the stored totals, but would leave no single row to lock or constrain.

**Constraints as a backstop.** `booked >= 0`, `reserved >= 0`, `reserved <= booked`, a single ledger row, a unique reference, a positive amount, a known status, and a completion time exactly when the status is final.

**Lock first, then decide.** Each write opens a transaction and runs `SELECT … FOR UPDATE` on the ledger row before reading anything else. Every later read in it therefore sees the latest committed data, at PostgreSQL's default isolation level. The order for a creation is lock, existing reference, funds, save. Optimistic versioning was considered, but needs retries that are harder to reason about.

**Writes ignore client disconnects.** If a client gives up mid-request, the write still finishes or fails as a whole. The client learns the outcome by repeating the request.

**Seed inside the migration.** The migration that creates the tables also inserts the ledger row. PostgreSQL applies both together or not at all, and migration history prevents a second insert. If the database is unavailable at startup, the process exits and Compose restarts it.

**Read the creation body by hand.** The framework's binding cannot tell apart the three 400 codes, and accepts some input the contract rejects. Parsing the JSON document directly gives exact control over `20000.0`, `2e4`, numeric strings, broken Unicode and oversized bodies.

**Match references to the very end of the text.** In .NET, `$` also matches before a trailing line break, so `TX-1\n` would pass. The pattern uses `\z` instead.

**Store timestamps at microsecond precision.** .NET is more precise than PostgreSQL. Without rounding first, a creation and its replay would return slightly different times.

**Structure.** One project: `Data/` (entities, context, migrations), `LedgerService` (all money movement), `Endpoints` (HTTP and validation). No repository or mediator layers.

**Tests over real HTTP.** xUnit starts the actual API on a random port. Each test gets its own database, so tests can run in parallel. A handler in the test client checks every response against `contracts/openapi.yaml`, so contract drift fails the build without separate tests.

**Backend-owned test command.** `backend/test.sh` runs the tests in containers against a throwaway PostgreSQL, and writes a TRX file to `test-results/`. The repository-wide command will call it later.

## Risks / Trade-offs

- [Writes run one at a time] → Each takes a few milliseconds. `be-reliability` measures it against the 200 ms target.
- [Stored totals could drift from the suspenses] → They change only together in one transaction, and tests compare them after every concurrency scenario.
- [A failure returns 500 where the contract says 503] → Known gap until `be-reliability`; financial state stays correct either way.
- [Concurrency tests may pass by luck] → Repeat each race many times, and confirm once that the tests fail with the lock removed.
- [A path containing `%00` gets a 400 without the contract's error body] → Accepted. The web server refuses it as malformed HTTP before any application code runs.
