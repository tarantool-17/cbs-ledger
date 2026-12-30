# Sequence diagrams

How each implemented endpoint works. "Client" is the browser or any API caller; the web app on port 3000 forwards `/api/*` requests unchanged.

- [Reserve money](#reserve-money): `POST /api/suspenses`
- [Commit](#commit): `POST /api/suspenses/{reference}/commit`
- [Unwind](#unwind): `POST /api/suspenses/{reference}/unwind`
- [Two writes at the same time](#two-writes-at-the-same-time)
- [Connection lost during a write](#connection-lost-during-a-write)
- [Read the balances](#read-the-balances): `GET /api/ledger`
- [List transactions](#list-transactions): `GET /api/suspenses`
- [Health](#health): `GET /health`
- [Startup](#startup)

Not repeated in every diagram:

- If the database is unavailable, every `/api` request returns 503 `ledger_unavailable`. Any other unexpected failure returns 500 `internal_error`. An unfinished transaction is rolled back.
- Every creation, commit and unwind writes one log line with its outcome.

## Reserve money

`POST /api/suspenses`

```mermaid
sequenceDiagram
    actor Client
    participant API as Endpoint
    participant Service as LedgerService
    participant DB as PostgreSQL

    Client->>API: POST /api/suspenses (reference, amountMinor)
    API->>API: Validate body, then reference, then amount
    alt Invalid input
        API-->>Client: 400 invalid_request, invalid_reference or invalid_amount
    else Valid input
        API->>Service: CreateAsync(reference, amountMinor)
        Service->>DB: BEGIN
        Service->>DB: SELECT ledger row FOR UPDATE
        Note over Service,DB: Waits here if another write holds the lock
        DB-->>Service: Booked and reserved
        Service->>DB: Find suspense by reference
        alt Exists with the same amount (replay)
            Service->>DB: ROLLBACK (nothing changed)
            Service-->>API: Existing transaction
            API-->>Client: 200 transaction in its current state
        else Exists with a different amount
            Service->>DB: ROLLBACK
            Service-->>API: Rejected
            API-->>Client: 409 reference_conflict
        else New, but amount is above available
            Service->>DB: ROLLBACK
            Service-->>API: Rejected
            API-->>Client: 409 insufficient_funds
        else New, and funds are sufficient
            Service->>DB: Insert suspense, reserved + amount
            Service->>DB: COMMIT (stored, lock released)
            Service-->>API: Created transaction
            API-->>Client: 201 transaction, status Suspense
        end
    end
```

## Commit

`POST /api/suspenses/{reference}/commit`

```mermaid
sequenceDiagram
    actor Client
    participant API as Endpoint
    participant Service as LedgerService
    participant DB as PostgreSQL

    Client->>API: POST /api/suspenses/{reference}/commit
    alt Invalid reference
        API-->>Client: 400 invalid_reference
    else Valid reference
        API->>Service: CommitAsync(reference)
        Service->>DB: BEGIN
        Service->>DB: SELECT ledger row FOR UPDATE
        DB-->>Service: Booked and reserved
        Service->>DB: Find suspense by reference
        alt Not found
            Service->>DB: ROLLBACK
            Service-->>API: Rejected
            API-->>Client: 404 unknown_reference
        else Already Committed (replay)
            Service->>DB: ROLLBACK (nothing changed)
            Service-->>API: Existing transaction
            API-->>Client: 200 same transaction
        else Already Unwound
            Service->>DB: ROLLBACK
            Service-->>API: Rejected
            API-->>Client: 409 already_unwound
        else Active suspense
            Service->>DB: Status Committed, reserved - amount, booked - amount
            Service->>DB: COMMIT (stored, lock released)
            Service-->>API: Updated transaction
            API-->>Client: 200 transaction, status Committed
        end
    end
```

## Unwind

`POST /api/suspenses/{reference}/unwind`

Same flow as commit, but booked does not change.

```mermaid
sequenceDiagram
    actor Client
    participant API as Endpoint
    participant Service as LedgerService
    participant DB as PostgreSQL

    Client->>API: POST /api/suspenses/{reference}/unwind
    alt Invalid reference
        API-->>Client: 400 invalid_reference
    else Valid reference
        API->>Service: UnwindAsync(reference)
        Service->>DB: BEGIN
        Service->>DB: SELECT ledger row FOR UPDATE
        DB-->>Service: Booked and reserved
        Service->>DB: Find suspense by reference
        alt Not found
            Service->>DB: ROLLBACK
            Service-->>API: Rejected
            API-->>Client: 404 unknown_reference
        else Already Unwound (replay)
            Service->>DB: ROLLBACK (nothing changed)
            Service-->>API: Existing transaction
            API-->>Client: 200 same transaction
        else Already Committed
            Service->>DB: ROLLBACK
            Service-->>API: Rejected
            API-->>Client: 409 already_committed
        else Active suspense
            Service->>DB: Status Unwound, reserved - amount
            Service->>DB: COMMIT (stored, lock released)
            Service-->>API: Updated transaction
            API-->>Client: 200 transaction, status Unwound
        end
    end
```

## Two writes at the same time

€800 is available and two requests each try to reserve €500. The lock on the single ledger row makes B decide on the balance A left behind.

```mermaid
sequenceDiagram
    participant A as Request A
    participant DB as PostgreSQL
    participant B as Request B

    A->>DB: SELECT ledger row FOR UPDATE
    DB-->>A: Locked, €800 available
    B->>DB: SELECT ledger row FOR UPDATE
    Note over DB,B: B waits for the lock
    A->>DB: Insert suspense, reserved + €500
    A->>DB: COMMIT, lock released
    Note over A: Returns 201
    DB-->>B: Locked, €300 available
    B->>DB: ROLLBACK, €500 does not fit
    Note over B: Returns 409 insufficient_funds
```

## Connection lost during a write

The API cannot know whether the `COMMIT` arrived, so it does not guess or retry. Repeating the request is always safe.

```mermaid
sequenceDiagram
    actor Client
    participant API
    participant DB as PostgreSQL

    Client->>API: POST /api/suspenses/TX-001/commit
    API->>DB: Lock, check and save changes
    API-xDB: COMMIT, then the connection is lost
    API-->>Client: 503 ledger_unavailable
    Client->>API: Same request again
    API->>DB: Lock and find TX-001
    alt The first COMMIT was stored
        DB-->>API: Already Committed
        API-->>Client: 200, nothing changes again
    else It was not stored
        DB-->>API: Still an active suspense
        API->>DB: Save changes and COMMIT
        API-->>Client: 200, money moves now
    end
```

## Read the balances

`GET /api/ledger`

Reads take no lock and never wait for writes. They see the last committed state.

```mermaid
sequenceDiagram
    actor Client
    participant API as Endpoint
    participant Service as LedgerService
    participant DB as PostgreSQL

    Client->>API: GET /api/ledger
    API->>Service: GetLedgerAsync()
    Service->>DB: SELECT ledger row
    DB-->>Service: Booked and reserved
    Service-->>API: Balances (available = booked - reserved)
    API-->>Client: 200 currency, booked, reserved, available
```

## List transactions

`GET /api/suspenses`

```mermaid
sequenceDiagram
    actor Client
    participant API as Endpoint
    participant Service as LedgerService
    participant DB as PostgreSQL

    Client->>API: GET /api/suspenses
    API->>Service: ListAsync()
    Service->>DB: SELECT all suspenses, newest first
    DB-->>Service: Rows
    Service-->>API: Transactions
    API-->>Client: 200 array (empty if there are none)
```

## Health

`GET /health`

```mermaid
sequenceDiagram
    actor Client
    participant API as Endpoint
    participant DB as PostgreSQL

    Client->>API: GET /health
    API->>DB: SELECT 1
    alt Database answers
        DB-->>API: 1
        API-->>Client: 200 healthy
    else Database unreachable
        API-->>Client: 503 unhealthy
    end
```

## Startup

The API accepts requests only after the database is up to date.

```mermaid
sequenceDiagram
    participant Compose as Docker Compose
    participant API
    participant DB as PostgreSQL

    Compose->>DB: Start
    Compose->>DB: Wait until healthy
    Compose->>API: Start
    API->>DB: Read migration history
    alt Fresh database
        API->>DB: Create tables and insert the €1,000.00 ledger row
    else Already up to date
        Note over API,DB: Nothing to do, no money is added
    end
    alt Success
        Note over API: Starts listening on port 8080
    else Database unavailable
        Note over API: Process exits
        Compose->>API: Restart
    end
```
