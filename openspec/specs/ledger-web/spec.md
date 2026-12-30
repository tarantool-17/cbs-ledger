# ledger-web Specification

## Purpose
Defines what a user sees and can do in the ledger web page, and how the page keeps showing the true state when operations are refused, fail or happen elsewhere.

## Requirements

### Requirement: Show balances
The page SHALL show the current values labelled `Booked balance`, `Reserved balance` and `Available balance`, in euros with two decimals (FR-01).

#### Scenario: Initial ledger
- **WHEN** the page is opened on a fresh installation
- **THEN** it shows €1,000.00, €0.00 and €1,000.00

### Requirement: Create a suspense
The page SHALL have inputs labelled `Reference` and `Amount` and a `Create suspense` button (FR-02).

#### Scenario: Successful creation
- **WHEN** the user enters `TX-001` and `200` and submits
- **THEN** 20000 cents are sent, a confirmation appears, the inputs are cleared, and the balances and list show the new state

#### Scenario: Reference already created with the same amount
- **WHEN** the submitted reference and amount already exist
- **THEN** the page says that the transaction already existed, and shows its current status

### Requirement: Amount entry
The amount SHALL be entered in euros with at most two decimals after a point, and converted to cents exactly. Anything else is refused with an explanation before a request is sent.

#### Scenario: Accepted amounts
- **WHEN** the user enters `200`, `200.5`, `0.29` or `1000.00`
- **THEN** 20000, 20050, 29 or 100000 cents are sent

#### Scenario: Refused amounts
- **WHEN** the user enters nothing, `0`, `-5`, `1,000`, `1.234`, `2e4`, `€5` or a number too large to handle exactly
- **THEN** a message explains the problem, the input is kept and no request is sent

### Requirement: Reference entry
The page SHALL refuse references that the contract does not allow, with an explanation, and never change what the user typed.

#### Scenario: Invalid reference
- **WHEN** the reference is empty, contains a space or has more than 100 characters
- **THEN** a message explains the problem, the input is kept and no request is sent

### Requirement: Show transactions
The page SHALL list every transaction, newest first, with its reference, amount in euros, status and available actions in one table row (FR-03).

#### Scenario: Different statuses
- **WHEN** there are active, committed and unwound transactions
- **THEN** each row shows its own status as `Suspense`, `Committed` or `Unwound`

#### Scenario: No transactions
- **WHEN** nothing has been created
- **THEN** the page says that there are no transactions yet

### Requirement: Commit and unwind
Rows with status `Suspense` SHALL have `Commit` and `Unwind` buttons that act immediately, without a dialog. Final rows SHALL have none (FR-04).

#### Scenario: Commit
- **WHEN** the user selects `Commit` on an active suspense
- **THEN** its status becomes `Committed`, its buttons disappear and the balances are updated

#### Scenario: Unwind
- **WHEN** the user selects `Unwind` on an active suspense
- **THEN** its status becomes `Unwound`, its buttons disappear and the balances are updated

### Requirement: One operation at a time
While an operation is running, the page SHALL disable all operation buttons, so a double click sends one request.

#### Scenario: Double click
- **WHEN** the user double-clicks `Commit`
- **THEN** exactly one request is sent

### Requirement: Explain rejections
When an operation is refused, the page SHALL show a message that explains why in plain language, and keep what the user entered (FR-05).

#### Scenario: Insufficient funds
- **WHEN** the amount is above the available balance
- **THEN** the message says so, and the inputs are kept

#### Scenario: Completed elsewhere
- **WHEN** the user selects `Unwind` on a suspense that was committed in another window
- **THEN** the message says that it was already committed, and the row shows `Committed`

#### Scenario: Outcome unknown
- **WHEN** the API answers 503, answers in an unknown format or cannot be reached
- **THEN** the message says that the operation could not be confirmed and that trying again is safe

### Requirement: Show the true state
The page SHALL reload balances and transactions after every operation, successful or not, and when its window becomes active again (FR-05).

#### Scenario: Page refresh
- **WHEN** the user refreshes the page
- **THEN** it shows the same balances and transactions as the API

#### Scenario: State cannot be loaded
- **WHEN** balances or transactions cannot be loaded
- **THEN** the page says so and offers to try again, and never presents missing values as zero

#### Scenario: Answers arrive out of order
- **WHEN** an older reload finishes after a newer one
- **THEN** the page keeps showing the newer state

### Requirement: Usable by keyboard and assistive technology
Every input and button SHALL be reachable by keyboard and have a name, and messages SHALL be announced to screen readers.

#### Scenario: Keyboard only
- **WHEN** the user fills in the form and presses Enter
- **THEN** the suspense is created and the confirmation is announced
