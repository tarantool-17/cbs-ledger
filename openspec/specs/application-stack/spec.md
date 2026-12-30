# application-stack Specification

## Purpose
Describes how the complete application is started locally, which addresses it serves and how its stored data outlives its containers.

## Requirements

### Requirement: Single start command
Running `docker compose up --build -d` from the repository root SHALL build and start the complete application, without other setup, paid services or private credentials.

#### Scenario: Clean checkout
- **WHEN** the command runs on a machine with only Docker and Compose
- **THEN** the web app responds at `http://localhost:3000` and the API responds at `http://localhost:8080`

### Requirement: Web app forwards API requests
The web app SHALL forward requests under `/api/` on port 3000 to the API, so the browser needs only one address.

#### Scenario: Forwarded request
- **WHEN** the same `/api/` request is sent to port 3000 and to port 8080
- **THEN** both return the same status and body

### Requirement: Health endpoint
The API SHALL expose `GET /health` on port 8080, outside the ledger contract, returning 200 when the API is running and can reach its database.

#### Scenario: Healthy
- **WHEN** the API and database are running
- **THEN** `GET /health` returns 200

#### Scenario: Database down
- **WHEN** the database is stopped while the API is running
- **THEN** `GET /health` returns 503 and the API keeps running

### Requirement: Data outlives containers
Database contents SHALL be kept in a named volume that survives `docker compose down` (BR-10).

#### Scenario: Containers recreated
- **WHEN** the stack is stopped with `docker compose down` and started again
- **THEN** data written before the shutdown is still present

#### Scenario: Clean reset
- **WHEN** the stack is stopped with `docker compose down -v` and started again
- **THEN** the ledger has its initial balance and no transactions

### Requirement: Recovery after a crash
Every long-running service SHALL restart automatically after an unexpected exit (NFR-01).

#### Scenario: API process dies
- **WHEN** the API process is killed inside its container
- **THEN** the container restarts and `GET /health` returns 200 again without manual action
