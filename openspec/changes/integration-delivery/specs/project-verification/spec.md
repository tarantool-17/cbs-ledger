# Spec Delta

## Purpose

Lets anyone with Docker check that the complete project works, and find the implementation and evidence behind each requirement.

## ADDED Requirements

### Requirement: One test command
`./test.sh` in the repository root SHALL run all API, browser and end-to-end tests, needing only Docker and Compose on the machine.

#### Scenario: Everything passes
- **WHEN** the command runs on a clean checkout
- **THEN** it shows the result of each suite and exits with 0

#### Scenario: Something fails
- **WHEN** any test in any suite fails
- **THEN** the other suites still finish, the failure is shown, and the command exits with an error

### Requirement: Test reports
The test command SHALL write machine-readable reports to `test-results/`: TRX for the API tests, and JUnit XML for the browser and end-to-end tests.

#### Scenario: Reports after a run
- **WHEN** the command finishes, whether or not tests failed
- **THEN** a new report exists for each suite, and none is left over from an earlier run

### Requirement: Tests leave the ledger alone
Tests and checks SHALL use separate containers and data, and SHALL work while the application is running.

#### Scenario: Application in use
- **WHEN** the tests run while the application is running
- **THEN** the application keeps working, and its balances and transactions do not change

### Requirement: Real stack tested end to end
The end-to-end tests SHALL use the brief's visible labels in a real browser against the real web app, API and database, and compare what is shown with the API.

#### Scenario: Main flows
- **WHEN** a user reserves money, commits, unwinds, is refused and refreshes the page
- **THEN** each result shown in the browser equals the state returned by the API

#### Scenario: Stop and start
- **WHEN** the containers are removed and created again without deleting the data
- **THEN** the browser shows the same balances and transactions as before

### Requirement: Automatic checks
Every pull request and every change to `main` SHALL run the tests, the contract check, and the load and crash checks, and keep the reports.

#### Scenario: Pull request
- **WHEN** a pull request is opened or updated
- **THEN** the result of each check appears on it, and the reports can be downloaded

### Requirement: Evidence for each requirement
The repository SHALL map every numbered requirement of the brief to its implementation and its tests, and name anything that is incomplete.

#### Scenario: Looking up a requirement
- **WHEN** a reader looks up any BR, NFR or FR number
- **THEN** they find the files that implement it and the tests or checks that verify it
