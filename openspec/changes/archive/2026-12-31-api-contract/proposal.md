# Proposal

## Why

Backend and frontend work can only proceed independently if both sides build against the same fixed agreement. The brief fixes the endpoints and status codes but leaves error bodies, extra fields and validation details open, so these need settling before either side starts.

## What Changes

- Add `contracts/openapi.yaml`, covering the five ledger endpoints, their schemas, every status code, stable error codes and examples.
- Add the repository layout: `backend/`, `frontend/` and `contracts/`.
- Add a walking skeleton: an API that only reports health and a web page that only shows a title, so both sides start from something that builds.
- Add a Docker Compose configuration that runs PostgreSQL, the API and the web app with one command.
- Add a short README and `CLAUDE.md` describing layout, ownership and commands.

**Out of scope:** ledger tables, any working `/api` endpoint, UI features, CI, and the test runner. Later changes cover these.

## Capabilities

### New Capabilities

- `ledger-api-contract`: what the published HTTP contract defines, including representations, statuses and error codes.
- `application-stack`: how the complete application starts, which ports it serves and how its data is kept.

### Modified Capabilities

None.

## Impact

- New top-level files and folders; there is no existing code.
- Later backend and frontend changes depend on the contract. Changing it afterwards needs its own change.
- Ports 3000 and 8080 must be free on the host. PostgreSQL is not published to the host.
