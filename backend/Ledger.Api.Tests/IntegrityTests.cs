using System.Net;
using Npgsql;

namespace Ledger.Api.Tests;

public class IntegrityTests : LedgerTest
{
    [Theory]
    [InlineData("UPDATE ledger SET booked_minor = -1, reserved_minor = -1")]
    [InlineData("UPDATE ledger SET reserved_minor = -1")]
    [InlineData("UPDATE ledger SET reserved_minor = booked_minor + 1")]
    [InlineData("INSERT INTO ledger VALUES (2, 1, 0)")]
    [InlineData("INSERT INTO ledger VALUES (1, 1, 0)")]
    [InlineData("INSERT INTO suspenses (reference, amount_minor, status, created_at) VALUES ('A', 1, 'Suspense', now())")]
    [InlineData("INSERT INTO suspenses (reference, amount_minor, status, created_at) VALUES ('', 1, 'Suspense', now())")]
    [InlineData("UPDATE suspenses SET amount_minor = 0")]
    [InlineData("UPDATE suspenses SET status = 'Other', completed_at = now()")]
    [InlineData("UPDATE suspenses SET status = 'Committed'")]
    [InlineData("UPDATE suspenses SET completed_at = now()")]
    public async Task Database_refuses_invalid_state(string sql)
    {
        await SucceedsAsync(CreateAsync("A", 100), HttpStatusCode.Created);

        var error = await Assert.ThrowsAsync<PostgresException>(() => SqlAsync(sql));

        Assert.StartsWith("23", error.SqlState); // integrity constraint violation
    }

    // The first trigger fails while the changes are being written, the second while they are being committed.
    [Theory]
    [InlineData("CREATE TRIGGER fail AFTER INSERT OR UPDATE ON suspenses FOR EACH ROW EXECUTE FUNCTION fail()")]
    [InlineData("CREATE CONSTRAINT TRIGGER fail AFTER INSERT OR UPDATE ON suspenses DEFERRABLE INITIALLY DEFERRED FOR EACH ROW EXECUTE FUNCTION fail()")]
    public async Task Failure_part_way_keeps_nothing_and_reveals_nothing(string trigger)
    {
        await SucceedsAsync(CreateAsync("A", 100), HttpStatusCode.Created);
        var before = await ListAsync();
        await SqlAsync("CREATE FUNCTION fail() RETURNS trigger LANGUAGE plpgsql AS $$ BEGIN RAISE 'secret detail'; END $$");
        await SqlAsync(trigger);

        foreach (var call in new[] { () => CreateAsync("B", 200), () => CommitAsync("A"), () => UnwindAsync("A") })
        {
            using var response = await call();
            Assert.Equal(HttpStatusCode.InternalServerError, response.StatusCode);
            Assert.Equal("""{"title":"An unexpected error occurred.","status":500,"code":"internal_error"}""",
                await response.Content.ReadAsStringAsync());
        }

        Assert.Equal(before, await ListAsync());
        await AssertBalancesAsync(100_000, 100, 99_900);

        await SqlAsync("DROP TRIGGER fail ON suspenses");
        await SucceedsAsync(CreateAsync("B", 200), HttpStatusCode.Created);
        await SucceedsAsync(CommitAsync("A"));
    }
}
