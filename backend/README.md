# Backend

.NET 10 API. All money movement is in `Ledger.Api/LedgerService.cs`. [Sequence diagrams](docs/sequence-diagrams.md) show how each endpoint works.

```sh
./test.sh                              # all tests, in containers; writes ../test-results/backend.trx
./test.sh --filter ConcurrencyTests    # some of them
```

The tests start the real API over HTTP against a throwaway PostgreSQL, and check every response against `../contracts/openapi.yaml`.

To run them without the test container, set `LEDGER_TEST_DB` to a PostgreSQL connection string and use `dotnet test Ledger.Api.Tests`.

## Load and crash checks

```sh
./check.sh          # both, in about a minute, on a separate throwaway stack
./check.sh load     # 1,000 transactions, 10 concurrent requests, 95th percentile below 200 ms
./check.sh crash    # kills the API and the database under load, then looks for lost operations
```

`TARGET_MS=100 ./check.sh load` changes the target.

## Logs

The API logs JSON lines. Every creation, commit and unwind writes exactly one, whether accepted, replayed, rejected or failed:

```sh
docker compose logs api --no-log-prefix | grep '"Reference":"TX-001"'
```

## Changing the database

After changing the entities, add a migration from `Ledger.Api/`:

```sh
dotnet tool restore
ConnectionStrings__Ledger=Host=unused dotnet ef migrations add <Name> -o Data/Migrations
```
