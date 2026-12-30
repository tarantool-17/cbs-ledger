using System.Text.Json;

namespace Ledger.Api.Tests;

public class OperationLogTests : LedgerTest
{
    [Fact]
    public async Task Every_operation_writes_exactly_one_line()
    {
        await CreateAsync("A", 100);
        await CreateAsync("A", 100);
        await CreateAsync("A", 200);
        await CreateAsync("B", 100_001);
        await CreateAsync("C", 0);
        await CreateRawAsync("{");
        await CommitAsync("A");
        await CommitAsync("A");
        await UnwindAsync("A");
        await UnwindAsync("nope");
        await CommitAsync("a%20b");
        await LedgerAsync();
        await ListAsync();

        Assert.Equal(
        [
            "Information create accepted A 100 201 Suspense -",
            "Information create replayed A 100 200 Suspense -",
            "Information create rejected A 200 409 - reference_conflict",
            "Information create rejected B 100001 409 - insufficient_funds",
            "Information create rejected C - 400 - invalid_amount",
            "Information create rejected - - 400 - invalid_request",
            "Information commit accepted A 100 200 Committed -",
            "Information commit replayed A 100 200 Committed -",
            "Information unwind rejected A - 409 - already_committed",
            "Information unwind rejected nope - 404 - unknown_reference",
            "Information commit rejected a b - 400 - invalid_reference",
        ], Logs.Operations);
    }

    [Fact]
    public async Task Unexpected_failure_is_logged_once_with_its_cause()
    {
        await SqlAsync("ALTER TABLE suspenses RENAME TO moved");
        await RejectedAsync(CreateAsync("A", 100), 500, "internal_error");
        await SqlAsync("ALTER TABLE moved RENAME TO suspenses");

        Assert.Equal(["Error create failed A 100 500 - internal_error"], Logs.Operations);
        var error = Assert.Single(Logs.All, l => l.GetProperty("LogLevel").GetString() == "Error");
        Assert.Contains("suspenses", error.GetProperty("Exception").GetString());
    }

    [Fact]
    public async Task Hostile_references_cannot_forge_or_flood_the_log()
    {
        var forged = "A\n{\"LogLevel\":\"Information\",\"Message\":\"fake\"}\r\n\"";
        var split = new string('x', 99) + "😀";
        foreach (var reference in new[] { forged, new string('x', 10_000), split })
            await RejectedAsync(CreateRawAsync(JsonSerializer.Serialize(new { reference, amountMinor = 1 })), 400, "invalid_reference");

        var lines = Logs.Operations; // also proves that every physical line is valid JSON
        Assert.Equal(3, lines.Length);
        Assert.Contains(forged, lines[0]);
        Assert.Contains($" {new string('x', 100)} ", lines[1]);
    }
}
