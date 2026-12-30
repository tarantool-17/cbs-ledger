using System.Net;

namespace Ledger.Api.Tests;

public class OperationTests : LedgerTest
{
    [Fact]
    public async Task Health_check_succeeds() =>
        Assert.Equal(HttpStatusCode.OK, (await Api.GetAsync("/health")).StatusCode);

    [Fact]
    public async Task Fresh_ledger_has_1000_euros_and_no_transactions()
    {
        await AssertBalancesAsync(100_000, 0, 100_000);
        Assert.Empty(await ListAsync());
    }

    [Fact]
    public async Task Restart_keeps_everything_and_adds_no_money()
    {
        await SucceedsAsync(CreateAsync("A", 20_000), HttpStatusCode.Created);
        await SucceedsAsync(CreateAsync("B", 5_000), HttpStatusCode.Created);
        await SucceedsAsync(CommitAsync("B"));
        var before = await ListAsync();

        await RestartApiAsync();

        await AssertBalancesAsync(95_000, 20_000, 75_000);
        Assert.Equal(before, await ListAsync());
    }

    [Fact]
    public async Task Create_reserves_the_amount()
    {
        var created = await SucceedsAsync(CreateAsync("TX-001", 20_000), HttpStatusCode.Created);

        Assert.Equal(("TX-001", 20_000L, "Suspense", null), (created.Reference, created.AmountMinor, created.Status, created.CompletedAt));
        await AssertBalancesAsync(100_000, 20_000, 80_000);
    }

    [Fact]
    public async Task Unwind_restores_the_balances()
    {
        await CreateAsync("TX-001", 20_000);
        var unwound = await SucceedsAsync(UnwindAsync("TX-001"));

        Assert.Equal("Unwound", unwound.Status);
        Assert.NotNull(unwound.CompletedAt);
        await AssertBalancesAsync(100_000, 0, 100_000);
    }

    [Fact]
    public async Task Commit_spends_the_reservation()
    {
        await CreateAsync("TX-001", 20_000);
        var committed = await SucceedsAsync(CommitAsync("TX-001"));

        Assert.Equal("Committed", committed.Status);
        Assert.NotNull(committed.CompletedAt);
        await AssertBalancesAsync(80_000, 0, 80_000);
    }

    [Fact]
    public async Task Whole_balance_can_be_reserved_but_not_a_cent_more()
    {
        await CreateAsync("A", 20_000);
        await RejectedAsync(CreateAsync("B", 80_001), 409, "insufficient_funds");
        await SucceedsAsync(CreateAsync("B", 80_000), HttpStatusCode.Created);

        await AssertBalancesAsync(100_000, 100_000, 0);
        await RejectedAsync(CreateAsync("C", 1), 409, "insufficient_funds");
        await RejectedAsync(CreateAsync("C", long.MaxValue), 409, "insufficient_funds");
        await AssertBalancesAsync(100_000, 100_000, 0);
    }

    [Fact]
    public async Task History_lists_every_transaction_newest_first()
    {
        await CreateAsync("A", 100);
        await CreateAsync("B", 200);
        await CreateAsync("C", 300);
        await CommitAsync("B");
        await UnwindAsync("A");

        Assert.Equal(
            [("C", 300L, "Suspense"), ("B", 200L, "Committed"), ("A", 100L, "Unwound")],
            (await ListAsync()).Select(t => (t.Reference, t.AmountMinor, t.Status)));
        await AssertBalancesAsync(99_800, 300, 99_500);
    }

    [Fact]
    public async Task References_are_case_sensitive()
    {
        await SucceedsAsync(CreateAsync("tx", 100), HttpStatusCode.Created);
        await SucceedsAsync(CreateAsync("TX", 200), HttpStatusCode.Created);
        await RejectedAsync(CommitAsync("Tx"), 404, "unknown_reference");
    }

    [Theory]
    [InlineData(true, "Committed")]
    [InlineData(false, "Unwound")]
    public async Task Replays_return_the_current_state_and_move_no_money(bool commit, string status)
    {
        Task<HttpResponseMessage> Complete() => commit ? CommitAsync("A") : UnwindAsync("A");

        var created = await SucceedsAsync(CreateAsync("A", 20_000), HttpStatusCode.Created);
        Assert.Equal(created, await SucceedsAsync(CreateAsync("A", 20_000)));
        await AssertBalancesAsync(100_000, 20_000, 80_000);

        var completed = await SucceedsAsync(Complete());
        var balances = await LedgerAsync();

        Assert.Equal(status, completed.Status);
        Assert.Equal(completed, await SucceedsAsync(Complete()));
        Assert.Equal(completed, await SucceedsAsync(CreateAsync("A", 20_000)));
        Assert.Equal(balances, await LedgerAsync());
        Assert.Single(await ListAsync());
    }

    [Fact]
    public async Task Without_funds_a_replay_succeeds_and_a_changed_amount_is_a_conflict()
    {
        await CreateAsync("A", 60_000);
        await CreateAsync("B", 40_000);

        await SucceedsAsync(CreateAsync("A", 60_000));
        await RejectedAsync(CreateAsync("A", 60_001), 409, "reference_conflict");
        await RejectedAsync(CreateAsync("A", 1), 409, "reference_conflict");
        await AssertBalancesAsync(100_000, 100_000, 0);
    }

    [Fact]
    public async Task Final_states_are_final()
    {
        await CreateAsync("A", 1_000);
        await CommitAsync("A");
        await CreateAsync("B", 2_000);
        await UnwindAsync("B");
        var before = await ListAsync();

        await RejectedAsync(UnwindAsync("A"), 409, "already_committed");
        await RejectedAsync(CommitAsync("B"), 409, "already_unwound");

        Assert.Equal(before, await ListAsync());
        await AssertBalancesAsync(99_000, 0, 99_000);
    }

    [Fact]
    public async Task Rejected_creation_leaves_its_reference_free()
    {
        await RejectedAsync(CreateAsync("A", 100_001), 409, "insufficient_funds");
        await RejectedAsync(CreateAsync("A", 0), 400, "invalid_amount");
        Assert.Empty(await ListAsync());

        await SucceedsAsync(CreateAsync("A", 100), HttpStatusCode.Created);
    }
}
