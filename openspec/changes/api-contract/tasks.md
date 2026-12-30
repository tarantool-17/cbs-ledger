# Tasks

## 1. Repository

- [x] 1.1 Commit the OpenSpec setup to `main` as the baseline, push it, and create branch `api-contract`; verify the branch exists on `origin` and the interview brief is not tracked
- [x] 1.2 Add `.gitignore` covering .NET, Node and `test-results/`; verify `git status` stays clean after building both apps

## 2. Contract

- [x] 2.1 Write `contracts/openapi.yaml` with the five operations, schemas, error codes and examples from the `ledger-api-contract` spec; verify an OpenAPI linter reports no errors and no invalid examples
- [x] 2.2 Check the contract against section 7 of the brief, line by line; verify every method, path, status code and field name matches

## 3. API skeleton

- [x] 3.1 Create `backend/Ledger.Api` with `GET /health`, including a database connection check; verify it returns 200 with PostgreSQL running and 503 without it
- [x] 3.2 Add a multi-stage Dockerfile that runs as a non-root user; verify the image builds and serves `/health` on 8080

## 4. Web skeleton

- [x] 4.1 Create `frontend/` with Next.js and TypeScript, a title page and the `/api` rewrite; verify the production build and type check pass
- [x] 4.2 Add a multi-stage Dockerfile that runs as a non-root user; verify the image builds and serves the page on 3000

## 5. Compose

- [x] 5.1 Add `compose.yaml` with the database, API and web services, health check, restart policy and named volume; verify `docker compose up --build -d` from a clean state serves ports 3000 and 8080
- [x] 5.2 Add `README.md` (start, stop, reset, layout) and a short `CLAUDE.md` (ownership and contract rules); verify every documented command runs as written

## 6. Integration checks

- [x] 6.1 Request the same unknown `/api/` path on ports 3000 and 8080; verify the status and body match
- [x] 6.2 Write a test row, run `docker compose down` and start again; verify the row remains, and that `down -v` removes it
- [x] 6.3 Kill the API process inside its container; verify the container restarts and `/health` returns 200

## Workflow follow-up

- Open a pull request and wait for approval before merging with a merge commit.
- Archive the change after the merge.
