# ledger-operations Specification

## Purpose
Defines how reserving, committing and unwinding money changes the ledger, and which rules always hold, whatever the order, repetition or timing of requests.

## Requirements

### Requirement: Initial ledger
A fresh installation SHALL have one EUR ledger with a booked balance of €1,000.00, nothing reserved and no transactions.

#### Scenario: First use
- **WHEN** the ledger is read on a fresh installation
- **THEN** booked is 100000, reserved is 0 and available is 100000

#### Scenario: Later starts
- **WHEN** the application starts again with existing data
- **THEN** the balances and transactions are unchanged and no money is added

### Requirement: Reserve money
Creating a suspense SHALL increase reserved and decrease available by its amount, leave booked unchanged, and record the transaction as `Suspense` (BR-01).

#### Scenario: Reserve part of the balance
- **WHEN** 20000 is reserved on the initial ledger
- **THEN** booked is 100000, reserved is 20000 and available is 80000

#### Scenario: Reserve the whole available balance
- **WHEN** a suspense equals the available balance
- **THEN** it is created and available becomes 0

### Requirement: Unwind a suspense
Unwinding an active suspense SHALL release its full amount: reserved decreases, available increases, booked is unchanged, and the status becomes `Unwound` (BR-02).

#### Scenario: Unwind restores the balances
- **WHEN** 20000 is reserved on the initial ledger and then unwound
- **THEN** booked is 100000, reserved is 0 and available is 100000

### Requirement: Commit a suspense
Committing an active suspense SHALL spend its full amount: reserved and booked both decrease, available is unchanged, and the status becomes `Committed` (BR-03).

#### Scenario: Commit spends the reservation
- **WHEN** 20000 is reserved on the initial ledger and then committed
- **THEN** booked is 80000, reserved is 0 and available is 80000

### Requirement: Transaction history
Every created suspense SHALL stay listed with its reference, original amount and current status, newest first (BR-04).

#### Scenario: Several independent suspenses
- **WHEN** three suspenses are created, one is committed and one is unwound
- **THEN** all three are listed, newest first, each with its own status and original amount

### Requirement: Balances never negative
Booked, reserved and available SHALL never be negative, and reserved SHALL always equal the total of all active suspenses (BR-06).

#### Scenario: Amount above the available balance
- **WHEN** a suspense of 80001 is requested while 80000 is available
- **THEN** it is rejected with `insufficient_funds`

#### Scenario: Stored state is protected independently
- **WHEN** an invalid balance, a duplicate reference or an invalid status is written directly to the database
- **THEN** the database rejects it

### Requirement: Final states are final
A committed or unwound transaction SHALL never change state again (BR-07).

#### Scenario: Unwind after commit
- **WHEN** a committed transaction is unwound
- **THEN** it is rejected with `already_committed` and stays `Committed`

#### Scenario: Commit after unwind
- **WHEN** an unwound transaction is committed
- **THEN** it is rejected with `already_unwound` and stays `Unwound`

### Requirement: Replays have no further effect
Repeating a successful creation, commit or unwind SHALL return the same transaction in its current state without changing any balance (BR-08).

#### Scenario: Creation replayed after completion
- **WHEN** a creation is repeated after its transaction was committed or unwound
- **THEN** the response is 200 with the final status, and no money is reserved

#### Scenario: Creation replayed without enough funds
- **WHEN** a creation is repeated while the available balance is below its amount
- **THEN** the response is 200 with the existing transaction

#### Scenario: Commit or unwind replayed
- **WHEN** a successful commit or unwind is repeated
- **THEN** the response is 200 with the same transaction, including the same `completedAt`

### Requirement: Competing requests take effect once
Concurrent requests SHALL produce the same result as if they had run one after another, and each successful operation SHALL take effect exactly once (BR-09).

#### Scenario: Same creation sent many times at once
- **WHEN** identical creations arrive together
- **THEN** exactly one returns 201, the others return 200, and the amount is reserved once

#### Scenario: Too many reservations at once
- **WHEN** 20 different suspenses of 10000 arrive together on the initial ledger
- **THEN** exactly 10 succeed, 10 are rejected with `insufficient_funds`, and available is 0

#### Scenario: Commit and unwind race
- **WHEN** commits and unwinds for the same suspense arrive together
- **THEN** only one kind succeeds, the other is rejected, and the balances match the final status

### Requirement: Rejected requests change nothing
A rejected or failed request SHALL leave balances and transactions exactly as they were (BR-10, NFR-03).

#### Scenario: Rejected creation leaves no record
- **WHEN** a creation is rejected for any reason
- **THEN** its reference is not listed and can be used in a later valid creation

#### Scenario: Failure part-way through
- **WHEN** an operation fails after changing some of the data but before completing
- **THEN** none of its changes are kept

### Requirement: Success means stored
A success response SHALL be sent only after the change is durably stored (BR-10, NFR-01).

#### Scenario: Application restarted after a success
- **WHEN** the application restarts after an operation returned success
- **THEN** the operation's result is still present
