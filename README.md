# Simplified Ledger

A single EUR ledger that starts with €1,000.00. Reserve money (a *suspense*), then commit it to spend it or unwind it to release it.

.NET 10 API, Next.js web app and PostgreSQL 17, run with Docker Compose.

## Run

Needs only Docker with Compose. Ports 3000 and 8080 must be free.

```sh
docker compose up --build -d
```

- Web app: http://localhost:3000
- API: http://localhost:8080, described in [contracts/openapi.yaml](contracts/openapi.yaml)

```sh
docker compose logs -f api   # one JSON line per financial operation
docker compose down          # stop and keep the ledger
```

### Start with a clean ledger

This **deletes all transactions** and returns to €1,000.00:

```sh
docker compose down -v
docker compose up --build -d
```

## Test

```sh
./test.sh            # all tests: API, browser and end-to-end
./test.sh backend    # one suite: backend, frontend or e2e
```

Everything runs in containers with separate data, so the application can stay running. The first run downloads about 2 GB, mostly the browser image. Reports are written to `test-results/`:

| Suite | What it tests | Report |
|---|---|---|
| backend | The real API over HTTP with a real PostgreSQL, including races and lost connections | `backend.trx` |
| frontend | The web app in Chromium with a simulated API | `frontend.xml` (JUnit) |
| e2e | The complete stack in Chromium, including an outage and recreated containers | `e2e-*.xml` (JUnit) |

```sh
./backend/check.sh   # load and crash checks, about a minute
```

This measures response times with 1,000 transactions and 10 concurrent requests, then kills the API and the database under load and checks that no confirmed operation is lost.

[REQUIREMENTS.md](REQUIREMENTS.md) maps each numbered requirement to its code and tests.

## Design decisions

- **One lock.** Every write first locks the single ledger row, then checks the rules and saves, all in one database transaction. Writes run one at a time, so competing requests cannot overspend or complete a suspense twice. See [LedgerService.cs](backend/Ledger.Api/LedgerService.cs) and the [sequence diagrams](backend/docs/sequence-diagrams.md).
- **The database enforces the rules too.** Constraints reject negative balances, duplicate references and invalid states, even if the code has a bug.
- **Stored balances.** Booked and reserved are stored and change together with the transaction; available is always calculated.
- **Safe to repeat.** If the API cannot confirm an operation, it answers 503 and does not retry. Repeating the request never moves money twice.
- **The contract comes first.** API tests check responses against `openapi.yaml`, and the web app's types are generated from it.
- **The page shows only what the API returned.** It reloads after every operation, successful or not.
- **Cents are integers.** Euro input is converted as text, never with floating point.

## Known limitations

- One API instance. Writes wait for each other, which is fast enough for the required load but limits throughput.
- The transaction list has no paging. It is meant for about 1,000 transactions.
- The web page does not update live. Changes made elsewhere appear after an operation, or when its window becomes active.
- A path containing `%00` gets a 400 without the usual error body, because the web server rejects it first.
- Database credentials are in `compose.yaml`. They are for local use only, and the database is not reachable from outside Compose.
- Crash checks kill processes, not the machine. For a power failure, the ledger relies on PostgreSQL's durable commits.
- The browser tests use Chromium only.

## How AI was used

Claude Code wrote the code, tests and documents, working from decisions I made and changes I approved.

- **Before coding**, open questions about scope, storage, locking, validation and testing were settled one by one.
- **Work was split into five changes**, each with a written proposal, specification and task list in [openspec/](openspec/), and each reviewed as its own pull request.
- **The results were checked, not assumed.** Protections such as the ledger lock and the double-click guard were removed on purpose to confirm that the tests fail without them. The crash check was confirmed to notice a deleted transaction.

## Layout

| Path | Contents |
|---|---|
| [contracts/](contracts/) | The HTTP contract shared by both sides |
| [backend/](backend/README.md) | API, its tests, and the load and crash checks |
| [frontend/](frontend/README.md) | Web app and its tests |
| [e2e/](e2e/) | Tests of the complete stack |
| [openspec/](openspec/) | Specifications and the history of changes |
