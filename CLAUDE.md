# Working in this repository

- `contracts/openapi.yaml` is the source of truth for the API. Change it only in its own OpenSpec change.
- Backend changes stay in `backend/`, frontend changes in `frontend/`.
- Amounts are integer cents everywhere. Never use floating point for money.
- Work is planned in `openspec/changes/`, one branch and pull request per change, merged with a merge commit.
- The interview brief must not be committed.
- `docker compose down -v` deletes the ledger data. Use a separate project (`docker compose -p <name>`) for tests.
