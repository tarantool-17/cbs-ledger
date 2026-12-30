# Design

## Context

`LedgerService` performs every write in one locked transaction. All exceptions currently become 500 `internal_error`. Npgsql waits up to 30 seconds for an answer, and logs are ASP.NET Core's default text output. The contract already defines 503 `ledger_unavailable`.

## Goals / Non-Goals

**Goals:**
- Prove recovery with real crashes, not simulated ones.
- Be able to answer "what happened to TX-001?" with one log search.

**Non-Goals:**
- High availability. While the database is down, the ledger is unavailable.
- Precise benchmarking. The load check is a pass or fail gate.

## Decisions

**Recognise an outage in one place.** The global exception handler walks through the inner exceptions, because EF Core wraps the original. These become 503: connection failures and timeouts from Npgsql, and PostgreSQL errors for lost connections, exhausted resources and shutdown. Everything else stays 500, so real bugs are not disguised as outages.

**No retries on the server.** After a lost connection, the server cannot know whether the operation was stored. Every operation is safe to repeat, so the client does it.

**Timeouts in the connection string.** 5 seconds to connect and 5 to answer. After an unanswered command the driver spends up to 5 more seconds trying to cancel it, so the worst case is about 10. (With 10 seconds to answer, a frozen database took just over 15.) A write waiting for the ledger lock counts towards the 5 seconds, which is far above the expected wait.

**One log line per operation, written by the endpoint layer.** That is the only place that sees validation errors, business rejections, successes and failures alike. It is written after the commit, so a success line is never wrong. Rejections are logged as information, because they are normal business results; outages and bugs are logged as errors.

**JSON logs.** They use .NET's built-in JSON formatter. It escapes line breaks and quotes, so a hostile reference cannot forge a line.

**Quieter framework logs.** ASP.NET Core logs warnings and above. EF Core's own error lines are switched off, because every exception already reaches our handler and would be logged twice, and the first start always produces one harmless failure. GSS encryption is disabled in the connection string, which removes a missing-library message.

**Test a lost confirmation with a small proxy.** The tests place a TCP proxy between the API and PostgreSQL. It can cut the connection just before or just after passing on the `COMMIT`. This is the only reliable way to hit that moment.

**Crash and load checks as one script.** `backend/check.sh` starts the API and database as a separate Compose project without published ports, so it cannot touch the evaluated ledger. The client is one Node.js file without packages, run in the image the frontend already uses. k6 was considered, but comparing every confirmed operation after a crash is awkward in it.

**Crash with `docker kill`.** It ends the process immediately, without a clean shutdown. Docker does not restart a container stopped this way, so the script starts it again. Automatic restart after a real crash was verified in `api-contract`.

## Risks / Trade-offs

- [Timings depend on the machine] → The target is 25 times stricter than the brief's five seconds, and the script prints the numbers.
- [A crash may miss an interesting moment] → Crash several times per run under constant load. The proxy tests cover the most delicate moment every time.
- [References appear in logs] → They are identifiers, not personal data, in this exercise.
