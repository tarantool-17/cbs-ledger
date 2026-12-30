# Tasks

## 1. Outages

- [x] 1.1 Return 503 `ledger_unavailable` for connection failures, timeouts and database shutdown; verify tests cover each ledger endpoint during an outage, a 400 for invalid input, recovery without a restart, and that other failures still return 500
- [x] 1.2 Set the connection and command timeouts in `compose.yaml`; verify a frozen database gives 503 within 15 seconds
- [x] 1.3 Add the test proxy and test a connection lost just before and just after the commit, for creation, commit and unwind; verify each repeat succeeds and money moves exactly once

## 2. Logs

- [x] 2.1 Switch to JSON logs and quieten the framework; verify a first start of the stack logs no errors
- [x] 2.2 Log one line per operation; verify tests cover accepted, replayed, rejected, invalid and failed operations, and a hostile reference

## 3. Crash and load checks

- [x] 3.1 Add `backend/check.sh` with the load check; verify it reports times per kind of request with 1,000 transactions and 10 concurrent requests, and exits with an error when the target is missed
- [x] 3.2 Add the crash check for the API and the database, with several kills each; verify every confirmed operation survives, and that the check fails when a confirmed operation is removed on purpose

## 4. Clean-up

- [x] 4.1 Add `WHERE id = 1` to the locking query; verify the concurrency tests pass
- [x] 4.2 Update `backend/README.md` and the sequence diagrams with the 503 response, logs and check command; verify the diagrams render and the commands run as written

## 5. Integration checks

- [x] 5.1 Run the full API test suite and `backend/check.sh`; verify both pass
- [x] 5.2 Stop and start the database of the Compose stack while calling ports 8080 and 3000; verify 503 on both and recovery without a restart

## Workflow follow-up

- Open a pull request and wait for approval before merging with a merge commit.
- Archive the change after the merge.
