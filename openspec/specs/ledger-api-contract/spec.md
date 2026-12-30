# ledger-api-contract Specification

## Purpose
Defines the published HTTP contract of the ledger, so that the backend and frontend can be built and tested independently and evaluated against the same agreement.

## Requirements

### Requirement: Machine-readable contract
The repository SHALL contain one valid OpenAPI document covering exactly these operations: `GET /api/ledger`, `GET /api/suspenses`, `POST /api/suspenses`, `POST /api/suspenses/{reference}/commit` and `POST /api/suspenses/{reference}/unwind`.

#### Scenario: Contract is valid
- **WHEN** the document is checked with an OpenAPI linter
- **THEN** it passes with no errors, and every example matches its schema

### Requirement: Ledger representation
The contract SHALL define the ledger object with required fields `currency`, `bookedMinor`, `reservedMinor` and `availableMinor`, where amounts are non-negative integers in cents (BR-06).

#### Scenario: Initial ledger example
- **WHEN** a reader looks up the `GET /api/ledger` response
- **THEN** the contract shows status 200 with `{"currency":"EUR","bookedMinor":100000,"reservedMinor":0,"availableMinor":100000}`

### Requirement: Transaction representation
The contract SHALL define the transaction object with required fields `reference`, `amountMinor`, `status`, `createdAt` and `completedAt`. `status` is one of `Suspense`, `Committed` or `Unwound`. Timestamps are UTC in RFC 3339 format (BR-04).

#### Scenario: Active suspense
- **WHEN** a transaction has status `Suspense`
- **THEN** its `completedAt` is null

#### Scenario: Final transaction
- **WHEN** a transaction has status `Committed` or `Unwound`
- **THEN** its `completedAt` is the time it reached that status

### Requirement: Transaction list
The contract SHALL define `GET /api/suspenses` as returning status 200 with a JSON array of every transaction, newest first and without pagination.

#### Scenario: No transactions
- **WHEN** no suspense has been created
- **THEN** the response is an empty array

### Requirement: Reference format
The contract SHALL define a valid reference as 1 to 100 characters from `A-Z a-z 0-9 . _ ~ -`, case-sensitive, excluding the values `.` and `..`. Other values are rejected and never trimmed or altered (BR-05).

#### Scenario: Invalid reference on creation
- **WHEN** the reference is missing, not a string, blank, longer than 100 characters or contains another character
- **THEN** the response is 400 with code `invalid_reference`

#### Scenario: Invalid reference on commit or unwind
- **WHEN** the reference in the path does not match the format
- **THEN** the response is 400 with code `invalid_reference`

### Requirement: Amount format
The contract SHALL define `amountMinor` as a positive JSON integer that fits in a signed 64-bit number, written without a fraction or exponent (BR-05).

#### Scenario: Invalid amount
- **WHEN** the amount is missing, null, a string, zero, negative, written as `200.5`, `20000.0` or `2e4`, or too large for 64 bits
- **THEN** the response is 400 with code `invalid_amount`

### Requirement: Creation outcomes
The contract SHALL define status 201 for a new transaction and 200 for a replay with the same reference and amount. Both return the transaction in its current state (BR-08).

#### Scenario: Conflicting reference
- **WHEN** an existing reference is reused with a different amount
- **THEN** the response is 409 with code `reference_conflict`, whether or not funds are sufficient

#### Scenario: Insufficient funds
- **WHEN** a new suspense exceeds the available balance
- **THEN** the response is 409 with code `insufficient_funds`

#### Scenario: Unreadable body
- **WHEN** the body is missing, is not valid JSON, is not a JSON object or is not sent as JSON
- **THEN** the response is 400 with code `invalid_request`

#### Scenario: Unknown fields
- **WHEN** a valid creation object contains additional fields
- **THEN** they are ignored

### Requirement: Commit and unwind outcomes
The contract SHALL define status 200 with the transaction for a successful commit or unwind, including a replay of the same operation (BR-07, BR-08).

#### Scenario: Unknown reference
- **WHEN** a valid reference does not exist
- **THEN** the response is 404 with code `unknown_reference`

#### Scenario: Incompatible final state
- **WHEN** a committed transaction is unwound, or an unwound transaction is committed
- **THEN** the response is 409 with code `already_committed` or `already_unwound` respectively

### Requirement: Error representation
The contract SHALL define every error as `application/problem+json` with required fields `title`, `status` and `code`, where `code` comes from a documented fixed list. Errors never contain internal details (NFR-03).

#### Scenario: Ledger temporarily unavailable
- **WHEN** the service cannot reach its data store or cannot confirm that an operation completed
- **THEN** the response is 503 with code `ledger_unavailable`, and the contract states that repeating the same request is safe

#### Scenario: Unexpected failure
- **WHEN** an unexpected error occurs
- **THEN** the response is 500 with code `internal_error`
