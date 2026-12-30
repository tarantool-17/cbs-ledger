# service-reliability Specification

## Purpose
Defines how the ledger service behaves when its database or its own process fails, how quickly it responds under the expected load, and how its operations can be traced afterwards.

## Requirements

### Requirement: Database outage
While the database is unavailable, the API SHALL keep running and answer every valid ledger request with 503 `ledger_unavailable`, without internal details (NFR-01, NFR-03).

#### Scenario: Database stopped
- **WHEN** the database is stopped and a valid ledger request is sent
- **THEN** the response is 503 with code `ledger_unavailable`

#### Scenario: Database returns
- **WHEN** the database is available again
- **THEN** requests succeed without restarting the API, and the ledger is unchanged

#### Scenario: Invalid request during an outage
- **WHEN** an invalid creation is sent while the database is stopped
- **THEN** the response is still 400

### Requirement: Bounded waiting
A request SHALL NOT wait indefinitely for the database. It ends with 503 within 15 seconds if the database accepts connections but does not answer.

#### Scenario: Database frozen
- **WHEN** the database is frozen while a request is running
- **THEN** the request ends with 503 `ledger_unavailable` within 15 seconds

### Requirement: Unconfirmed operations are safe to repeat
When the API cannot tell whether an operation was stored, it SHALL answer 503, and repeating the request SHALL complete it exactly once (BR-08, BR-09).

#### Scenario: Connection lost while completing
- **WHEN** the database stores an operation but the connection drops before it confirms
- **THEN** the response is 503, and repeating the request returns success with the money moved once

#### Scenario: Connection lost before completing
- **WHEN** the connection drops before the operation is stored
- **THEN** the response is 503, nothing has changed, and repeating the request performs the operation

### Requirement: No confirmed operation is lost
Every operation that returned success SHALL still be present after the API or the database is killed without warning, and the balances SHALL match the transactions (NFR-01, BR-10).

#### Scenario: API killed under load
- **WHEN** the API is killed while 10 clients are creating, committing and unwinding
- **THEN** after it starts again, every confirmed operation is present and the balances match the transactions

#### Scenario: Database killed under load
- **WHEN** the database is killed under the same load
- **THEN** after it starts again, every confirmed operation is present and the balances match the transactions

### Requirement: Response time
With 1,000 recorded transactions and 10 concurrent requests, at least 95% of requests of each kind SHALL complete within 200 ms on a development machine, and none may fail (NFR-02).

#### Scenario: Load check
- **WHEN** the load check runs against a ledger with 1,000 transactions
- **THEN** it reports the times for each kind of request, and fails if any 95th percentile reaches 200 ms or any request fails

### Requirement: Operation log
Every creation, commit and unwind request SHALL produce exactly one JSON log line with the operation, reference, amount when known, outcome, HTTP status and error code (NFR-04).

#### Scenario: Accepted operation
- **WHEN** an operation succeeds
- **THEN** one line shows its reference, amount and resulting status, and whether it was a replay

#### Scenario: Rejected or failed operation
- **WHEN** an operation is rejected or fails
- **THEN** one line shows its reference and the same error code the client received

#### Scenario: Hostile reference
- **WHEN** a rejected reference contains line breaks, quotes or thousands of characters
- **THEN** it cannot create or break a log line, and is cut to 100 characters
