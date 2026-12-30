# Spec Delta

## MODIFIED Requirements

### Requirement: Data outlives containers
Database contents SHALL be kept in a named volume that survives `docker compose down` (BR-10).

#### Scenario: Containers recreated
- **WHEN** the stack is stopped with `docker compose down` and started again
- **THEN** data written before the shutdown is still present

#### Scenario: Clean reset
- **WHEN** the stack is stopped with `docker compose down -v` and started again
- **THEN** the ledger has its initial balance and no transactions
