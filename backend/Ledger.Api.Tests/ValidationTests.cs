using System.Net;

namespace Ledger.Api.Tests;

public class ValidationTests : LedgerTest
{
    private async Task AssertInvalidAsync(string code, IEnumerable<string> bodies)
    {
        foreach (var body in bodies)
        {
            using var response = await CreateRawAsync(body);
            Assert.True(response.StatusCode == HttpStatusCode.BadRequest && await CodeAsync(response) == code,
                $"{body[..Math.Min(body.Length, 80)]} -> {await response.Content.ReadAsStringAsync()}");
        }
        Assert.Empty(await ListAsync());
        await AssertBalancesAsync(100_000, 0, 100_000);
    }

    [Fact]
    public async Task Unreadable_bodies_are_invalid_requests()
    {
        await AssertInvalidAsync("invalid_request",
        [
            "", " ", "null", "[]", "1", "\"text\"", "{", "{\"reference\":\"A\",}", "not json",
            """[{"reference":"A","amountMinor":1}]""",
            """{"reference":"A","amountMinor":1} extra""",
            """{"reference":"A","amountMinor":01}""",
            $$"""{"reference":"A","amountMinor":1,"padding":"{{new string('x', CreateSuspenseRequest.MaxBodyBytes)}}"}""",
        ]);
        await RejectedAsync(CreateRawAsync("""{"reference":"A","amountMinor":1}""", "text/plain"), 400, "invalid_request");
    }

    [Fact]
    public Task Invalid_references_are_rejected() =>
        AssertInvalidAsync("invalid_reference", new[]
        {
            "null", "1", "true", "{}", "[]", "\"\"", "\" \"", "\" A\"", "\"A \"", "\"A B\"", "\"A/B\"", "\"A%20B\"", "\"A?\"", "\"é\"",
            "\".\"", "\"..\"", "\"A\\n\"", "\"A\\u0000\"", "\"\\ud800\"", $"\"{new string('x', 101)}\"",
        }.Select(reference => $$"""{"reference":{{reference}},"amountMinor":1}""")
        .Append("""{"amountMinor":1}""")
        .Append("""{"Reference":"A","amountMinor":1}""")
        .Append("{}")
        .Append("""{"reference":" ","amountMinor":0}"""));

    [Fact]
    public Task Invalid_amounts_are_rejected() =>
        AssertInvalidAsync("invalid_amount", new[]
        {
            "null", "\"20000\"", "\"\"", "true", "{}", "[1]", "0", "-0", "-1", "200.5", "20000.0", "2e4", "2E4",
            "9223372036854775808", "-9223372036854775809", "1e400",
        }.Select(amount => $$"""{"reference":"A","amountMinor":{{amount}}}""")
        .Append("""{"reference":"A"}"""));

    [Fact]
    public async Task Valid_edge_cases_are_accepted()
    {
        var references = new[] { "a", "...", "~", "A.b_c-d~9", new string('x', 100) };
        foreach (var reference in references)
        {
            await SucceedsAsync(CreateAsync(reference, 1), HttpStatusCode.Created);
            await SucceedsAsync(CommitAsync(reference));
        }
        await SucceedsAsync(CreateRawAsync("""{"reference":"extra","amountMinor":1,"note":"ignored"}"""), HttpStatusCode.Created);
        await SucceedsAsync(CreateRawAsync("""{"reference":"charset","amountMinor":1}""", "application/json; charset=utf-8"), HttpStatusCode.Created);
    }

    [Theory]
    [InlineData("A%20B")]
    [InlineData("%20")]
    [InlineData("A%0A")]
    [InlineData("A%2FB")]
    [InlineData("%C3%A9")]
    public async Task Invalid_references_in_the_path_are_rejected(string reference)
    {
        await RejectedAsync(CommitAsync(reference), 400, "invalid_reference");
        await RejectedAsync(UnwindAsync(reference), 400, "invalid_reference");
    }

    [Fact]
    public async Task Unknown_and_overlong_references_in_the_path_are_told_apart()
    {
        await RejectedAsync(CommitAsync("unknown"), 404, "unknown_reference");
        await RejectedAsync(UnwindAsync("unknown"), 404, "unknown_reference");
        await RejectedAsync(CommitAsync(new string('x', 101)), 400, "invalid_reference");
    }
}
