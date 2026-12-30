# Simplified Ledger

A single EUR ledger: reserve money (suspense), then commit or unwind it.

## Run

Requires Docker with Compose. Ports 3000 and 8080 must be free.

```sh
docker compose up --build -d   # start: web on http://localhost:3000, API on http://localhost:8080
docker compose logs -f api     # follow the API logs
docker compose down            # stop, keeping the ledger data
docker compose down -v         # stop and DELETE the ledger data, for a clean start
```

## Layout

| Path | Contents |
|---|---|
| `contracts/openapi.yaml` | The HTTP contract shared by both sides |
| `backend/` | .NET 10 API |
| `frontend/` | Next.js web app |
| `openspec/` | Specs and change proposals |

Check the contract with `npx @redocly/cli lint contracts/openapi.yaml`.
