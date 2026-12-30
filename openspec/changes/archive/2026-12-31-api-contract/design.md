# Design

## Context

The repository contains no code yet. The brief fixes the endpoints, ports and start command; see `proposal.md` for motivation. After this change the backend and frontend are built separately, so anything both sides touch has to be settled here.

## Goals / Non-Goals

**Goals:**
- Both sides can start from a building, running skeleton.
- The backend and frontend changes do not need to edit the same files.

**Non-Goals:**
- Implementing the contract. The skeleton returns no ledger data.
- Generating server code from the contract.

## Decisions

**Write the contract by hand, before the code.** Generating it from the API would make the frontend wait for the backend and would describe whatever was built. Later, backend tests check real responses against the file and the frontend generates its types from it.

**Use OpenAPI 3.0.3.** 3.1 is newer, but 3.0 has the broadest support across .NET validators and TypeScript generators, and nothing here needs 3.1. Nullable timestamps use `nullable: true`.

**State number formatting in prose.** JSON Schema treats `20000.0` as an integer, so the schema alone cannot forbid it. The description and an error example carry that rule, and backend tests enforce it.

**One `code` per rejection reason.** Clients choose messages by `code`, never by `title`. The list is `invalid_request`, `invalid_reference`, `invalid_amount`, `unknown_reference`, `reference_conflict`, `insufficient_funds`, `already_committed`, `already_unwound`, `ledger_unavailable` and `internal_error`. If both fields are invalid, the reference is reported first.

**Declare all three services now.** With only the database declared, both later changes would have to edit `compose.yaml`. Minimal applications avoid that and prove the wiring early.

**Forward `/api` with a Next.js rewrite.** It takes a few lines of configuration and no proxy code. Next.js fixes the destination at build time, which is acceptable because the API is always `http://api:8080` inside Compose; an environment variable overrides it for local development. When the API is unreachable, the rewrite returns a plain error rather than our error format, so the frontend must handle responses without a `code`.

**Keep PostgreSQL private to the Compose network.** This avoids a clash with a database already using port 5432. The credentials in `compose.yaml` are local-only and not secret.

**Start order.** The API waits for the database health check. All services use `restart: unless-stopped`.

**Layout**

    contracts/openapi.yaml
    backend/Ledger.Api/     .NET 10 minimal API
    frontend/               Next.js, TypeScript
    compose.yaml

## Risks / Trade-offs

- [The contract turns out wrong during implementation] → Correct it in a small shared change, so both sides see it.
- [Contract and implementation drift apart] → Backend tests validate real responses against the file in `be-ledger-operations`.
- [`docker compose down -v` deletes the ledger] → The README labels it as the evaluation reset.
