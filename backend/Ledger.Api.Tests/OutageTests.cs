using System.Diagnostics;
using System.Net;
using Npgsql;

namespace Ledger.Api.Tests;

public class OutageTests : LedgerTest, IDisposable
{
    private readonly DatabaseProxy _proxy;

    public OutageTests()
    {
        var server = new NpgsqlConnectionStringBuilder(ConnectionString);
        _proxy = new DatabaseProxy(server.Host!, server.Port);
    }

    protected override string ApiConnectionString =>
        new NpgsqlConnectionStringBuilder(ConnectionString) { Host = "127.0.0.1", Port = _proxy.Port, Timeout = 2, CommandTimeout = 2 }.ConnectionString;

    public void Dispose() => _proxy.Dispose();

    private Task<HttpResponseMessage>[] EveryEndpoint() =>
        [Api.GetAsync("/api/ledger"), Api.GetAsync("/api/suspenses"), CreateAsync("B", 200), CommitAsync("A"), UnwindAsync("A")];

    [Theory]
    [InlineData(ProxyMode.Down)]
    [InlineData(ProxyMode.Frozen)]
    public async Task Outage_gives_503_everywhere_and_recovers_by_itself(ProxyMode outage)
    {
        await SucceedsAsync(CreateAsync("A", 100), HttpStatusCode.Created);

        _proxy.Mode = outage;
        var elapsed = Stopwatch.StartNew();
        foreach (var call in EveryEndpoint())
            await RejectedAsync(call, 503, "ledger_unavailable");
        Assert.InRange(elapsed.Elapsed, TimeSpan.Zero, TimeSpan.FromSeconds(10));

        await RejectedAsync(CreateAsync("B", 0), 400, "invalid_amount");
        Assert.Equal(HttpStatusCode.ServiceUnavailable, (await Api.GetAsync("/health")).StatusCode);

        _proxy.Mode = ProxyMode.Down; // also drops what a frozen connection still holds
        _proxy.Mode = ProxyMode.Forward;
        Assert.Equal(HttpStatusCode.OK, (await Api.GetAsync("/health")).StatusCode);
        Assert.Equal("Suspense", Assert.Single(await ListAsync()).Status);
        await AssertBalancesAsync(100_000, 100, 99_900);
        await SucceedsAsync(CommitAsync("A"));
        Assert.Contains("Error commit failed A - 503 - ledger_unavailable", Logs.Operations);
    }

    [Theory]
    [InlineData(ProxyMode.CutBeforeCommit, false)]
    [InlineData(ProxyMode.CutAfterCommit, true)]
    public async Task Repeating_an_unconfirmed_operation_moves_money_once(ProxyMode cut, bool stored)
    {
        // Creation
        _proxy.Mode = cut;
        await RejectedAsync(CreateAsync("A", 1_000), 503, "ledger_unavailable");
        await AssertBalancesAsync(100_000, stored ? 1_000 : 0, stored ? 99_000 : 100_000);
        await SucceedsAsync(CreateAsync("A", 1_000), stored ? HttpStatusCode.OK : HttpStatusCode.Created);
        await AssertBalancesAsync(100_000, 1_000, 99_000);

        // Commit
        _proxy.Mode = cut;
        await RejectedAsync(CommitAsync("A"), 503, "ledger_unavailable");
        await AssertBalancesAsync(stored ? 99_000 : 100_000, stored ? 0 : 1_000, 99_000);
        Assert.Equal("Committed", (await SucceedsAsync(CommitAsync("A"))).Status);
        await AssertBalancesAsync(99_000, 0, 99_000);

        // Unwind
        await SucceedsAsync(CreateAsync("B", 500), HttpStatusCode.Created);
        _proxy.Mode = cut;
        await RejectedAsync(UnwindAsync("B"), 503, "ledger_unavailable");
        await AssertBalancesAsync(99_000, stored ? 0 : 500, stored ? 99_000 : 98_500);
        Assert.Equal("Unwound", (await SucceedsAsync(UnwindAsync("B"))).Status);
        await AssertBalancesAsync(99_000, 0, 99_000);
    }
}
