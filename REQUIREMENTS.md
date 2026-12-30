# Requirements

Where each numbered requirement is implemented and how it is verified. Everything is implemented; the limits are listed in the [README](README.md#known-limitations).

Tests run with `./test.sh`, checks with `./backend/check.sh`.

## Business requirements

| ID | Requirement | Implementation | Verification |
|---|---|---|---|
| BR-01 | Reserve money | `CreateAsync` in [LedgerService.cs](backend/Ledger.Api/LedgerService.cs) | `Create_reserves_the_amount` in [OperationTests.cs](backend/Ledger.Api.Tests/OperationTests.cs), [flows.spec.ts](e2e/flows.spec.ts) |
| BR-02 | Unwind in full | `UnwindAsync` in [LedgerService.cs](backend/Ledger.Api/LedgerService.cs) | `Unwind_restores_the_balances` in [OperationTests.cs](backend/Ledger.Api.Tests/OperationTests.cs), [flows.spec.ts](e2e/flows.spec.ts) |
| BR-03 | Commit in full | `CommitAsync` in [LedgerService.cs](backend/Ledger.Api/LedgerService.cs) | `Commit_spends_the_reservation` in [OperationTests.cs](backend/Ledger.Api.Tests/OperationTests.cs), [flows.spec.ts](e2e/flows.spec.ts) |
| BR-04 | Transaction history | [SuspenseTransaction.cs](backend/Ledger.Api/Data/SuspenseTransaction.cs), `GET /api/suspenses` in [Endpoints.cs](backend/Ledger.Api/Endpoints.cs) | `History_lists_every_transaction_newest_first` in [OperationTests.cs](backend/Ledger.Api.Tests/OperationTests.cs) |
| BR-05 | Unique reference, positive amount in cents | [CreateSuspenseRequest.cs](backend/Ledger.Api/CreateSuspenseRequest.cs), constraints in [LedgerDb.cs](backend/Ledger.Api/Data/LedgerDb.cs) | [ValidationTests.cs](backend/Ledger.Api.Tests/ValidationTests.cs), `Database_refuses_invalid_state` in [IntegrityTests.cs](backend/Ledger.Api.Tests/IntegrityTests.cs) |
| BR-06 | No overspending, never negative | Funds check in [LedgerService.cs](backend/Ledger.Api/LedgerService.cs), constraints in [LedgerDb.cs](backend/Ledger.Api/Data/LedgerDb.cs) | `Whole_balance_can_be_reserved_but_not_a_cent_more` in [OperationTests.cs](backend/Ledger.Api.Tests/OperationTests.cs), `Different_creations_never_overspend` in [ConcurrencyTests.cs](backend/Ledger.Api.Tests/ConcurrencyTests.cs) |
| BR-07 | Final states are final, unknown references refused | `CompleteAsync` in [LedgerService.cs](backend/Ledger.Api/LedgerService.cs) | `Final_states_are_final` in [OperationTests.cs](backend/Ledger.Api.Tests/OperationTests.cs), unknown references in [ValidationTests.cs](backend/Ledger.Api.Tests/ValidationTests.cs) |
| BR-08 | Replays have no further effect | Replay checks in [LedgerService.cs](backend/Ledger.Api/LedgerService.cs) | `Replays_return_the_current_state_and_move_no_money` and `Without_funds_a_replay_succeeds_and_a_changed_amount_is_a_conflict` in [OperationTests.cs](backend/Ledger.Api.Tests/OperationTests.cs) |
| BR-09 | Concurrent requests take effect exactly once | `WithLockedLedgerAsync` in [LedgerService.cs](backend/Ledger.Api/LedgerService.cs) | [ConcurrencyTests.cs](backend/Ledger.Api.Tests/ConcurrencyTests.cs); these fail when the lock is removed |
| BR-10 | Survives restarts, failures change nothing | Transactions in [LedgerService.cs](backend/Ledger.Api/LedgerService.cs), named volume in [compose.yaml](compose.yaml) | [restart.spec.ts](e2e/restart.spec.ts), `Failure_part_way_keeps_nothing_and_reveals_nothing` in [IntegrityTests.cs](backend/Ledger.Api.Tests/IntegrityTests.cs) |

## Non-functional requirements

| ID | Requirement | Implementation | Verification |
|---|---|---|---|
| NFR-01 | Recovery without losing acknowledged operations | Reply only after the database commit, restart policy in [compose.yaml](compose.yaml) | Crash check in [client.mjs](backend/checks/client.mjs), lost connections in [OutageTests.cs](backend/Ledger.Api.Tests/OutageTests.cs) |
| NFR-02 | 1,000 transactions, 10 concurrent requests, 95% within 5 s | One short transaction per write | Load check in [client.mjs](backend/checks/client.mjs). Target 200 ms; slowest measured 95th percentile 55 ms on a development machine |
| NFR-03 | Invalid requests are harmless and reveal nothing | [CreateSuspenseRequest.cs](backend/Ledger.Api/CreateSuspenseRequest.cs), [ErrorCodes.cs](backend/Ledger.Api/ErrorCodes.cs), [DatabaseOutage.cs](backend/Ledger.Api/DatabaseOutage.cs) | [ValidationTests.cs](backend/Ledger.Api.Tests/ValidationTests.cs), [IntegrityTests.cs](backend/Ledger.Api.Tests/IntegrityTests.cs) |
| NFR-04 | Operations traceable in container logs | [OperationLog.cs](backend/Ledger.Api/OperationLog.cs) | [OperationLogTests.cs](backend/Ledger.Api.Tests/OperationLogTests.cs) |

## Frontend requirements

All implemented in [ledger-page.tsx](frontend/components/ledger-page.tsx), with requests and messages in [api.ts](frontend/lib/api.ts). Verified with a simulated API in [ledger.spec.ts](frontend/tests/ledger.spec.ts) and against the real stack in [flows.spec.ts](e2e/flows.spec.ts).

| ID | Requirement | Verification |
|---|---|---|
| FR-01 | Show the three balances | "shows the initial balances and an empty list" |
| FR-02 | Create a suspense | "creating a suspense", exact cents in [money.spec.ts](frontend/tests/money.spec.ts) |
| FR-03 | Show transactions and status | "lists transactions newest first, with actions only for active ones" |
| FR-04 | Commit or unwind an active suspense | "completing a suspense" |
| FR-05 | Explain rejections, reflect the backend state | "messages", "shows the real status when it was completed in another window", [outage.spec.ts](e2e/outage.spec.ts) |

## Execution and contract

| Section | Verification |
|---|---|
| 6, Docker Compose | [compose.yaml](compose.yaml), run as delivered by [e2e/test.sh](e2e/test.sh) apart from the published ports |
| 7, HTTP contract | [openapi.yaml](contracts/openapi.yaml); every tested response is checked against it by [ContractHandler.cs](backend/Ledger.Api.Tests/ContractHandler.cs) |
| 8, tests and reports | [test.sh](test.sh) |
