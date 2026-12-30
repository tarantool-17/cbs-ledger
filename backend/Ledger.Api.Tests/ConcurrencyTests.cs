using System.Net;

namespace Ledger.Api.Tests;

/// <summary>Each race is repeated, because a single lucky run proves nothing.</summary>
public class ConcurrencyTests : LedgerTest
{
    private const int Rounds = 20;

    private static async Task<HttpStatusCode[]> TogetherAsync(int count, Func<int, Task<HttpResponseMessage>> call)
    {
        var responses = await Task.WhenAll(Enumerable.Range(0, count).Select(i => Task.Run(() => call(i))));
        return [.. responses.Select(r => r.StatusCode)];
    }

    [Fact]
    public async Task Identical_creations_reserve_once()
    {
        for (var round = 1; round <= Rounds; round++)
        {
            var statuses = await TogetherAsync(10, _ => CreateAsync($"R{round}", 1_000));

            Assert.Single(statuses, HttpStatusCode.Created);
            Assert.Equal(9, statuses.Count(s => s == HttpStatusCode.OK));
            await AssertBalancesAsync(100_000, round * 1_000, 100_000 - round * 1_000);
            await AssertBalancesMatchTransactionsAsync();
        }
    }

    [Fact]
    public async Task Different_creations_never_overspend()
    {
        for (var round = 1; round <= Rounds; round++)
        {
            var statuses = await TogetherAsync(20, i => CreateAsync($"R{round}-{i}", 10_000));

            Assert.Equal(10, statuses.Count(s => s == HttpStatusCode.Created));
            Assert.Equal(10, statuses.Count(s => s == HttpStatusCode.Conflict));
            await AssertBalancesAsync(100_000, 100_000, 0);
            await AssertBalancesMatchTransactionsAsync();

            // Release everything, also concurrently, so the next round starts with the full balance.
            var active = (await ListAsync()).Where(t => t.Status == "Suspense").ToArray();
            Assert.All(await TogetherAsync(active.Length, i => UnwindAsync(active[i].Reference)), s => Assert.Equal(HttpStatusCode.OK, s));
            await AssertBalancesAsync(100_000, 0, 100_000);
        }
    }

    [Fact]
    public async Task Commit_and_unwind_cannot_both_win()
    {
        for (var round = 1; round <= Rounds; round++)
        {
            var reference = $"R{round}";
            await SucceedsAsync(CreateAsync(reference, 1_000), HttpStatusCode.Created);

            var statuses = await TogetherAsync(10, i => i % 2 == 0 ? CommitAsync(reference) : UnwindAsync(reference));

            var committed = (await ListAsync())[0].Status == "Committed";
            for (var i = 0; i < statuses.Length; i++)
                Assert.Equal(committed == (i % 2 == 0) ? HttpStatusCode.OK : HttpStatusCode.Conflict, statuses[i]);
            await AssertBalancesMatchTransactionsAsync();
        }
    }
}
