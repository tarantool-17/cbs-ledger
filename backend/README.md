# Backend

.NET 10 API. All money movement is in `Ledger.Api/LedgerService.cs`. [Sequence diagrams](docs/sequence-diagrams.md) show how each endpoint works.

```sh
./test.sh                              # all tests, in containers; writes ../test-results/backend.trx
./test.sh --filter ConcurrencyTests    # some of them
```

The tests start the real API over HTTP against a throwaway PostgreSQL, and check every response against `../contracts/openapi.yaml`.

To run them without the test container, set `LEDGER_TEST_DB` to a PostgreSQL connection string and use `dotnet test Ledger.Api.Tests`.

After changing the entities, add a migration from `Ledger.Api/`:

```sh
dotnet tool restore
ConnectionStrings__Ledger=Host=unused dotnet ef migrations add <Name> -o Data/Migrations
```
