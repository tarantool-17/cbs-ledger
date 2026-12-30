using Xunit.Sdk;

namespace Ledger.Api.Tests;

/// <summary>Proves that the contract check in the test client can fail.</summary>
public class ContractHandlerTests
{
    private const string Valid = """{"currency":"EUR","bookedMinor":1,"reservedMinor":0,"availableMinor":1}""";

    [Fact]
    public Task Accepts_a_matching_response() =>
        ContractHandler.VerifyAsync("GET", "/api/ledger", 200, "application/json", Valid);

    [Fact]
    public Task Accepts_a_null_completion_time() =>
        ContractHandler.VerifyAsync("POST", "/api/suspenses", 201, "application/json",
            """{"reference":"A","amountMinor":1,"status":"Suspense","createdAt":"2026-01-01T00:00:00Z","completedAt":null}""");

    [Theory]
    [InlineData(418, "application/json", Valid)]
    [InlineData(200, "text/plain", Valid)]
    [InlineData(200, "application/json", """{"currency":"EUR","bookedMinor":1,"reservedMinor":0}""")]
    [InlineData(200, "application/json", """{"currency":"USD","bookedMinor":1,"reservedMinor":0,"availableMinor":1}""")]
    [InlineData(200, "application/json", """{"currency":"EUR","bookedMinor":-1,"reservedMinor":0,"availableMinor":1}""")]
    public Task Refuses_anything_else(int status, string mediaType, string body) =>
        Assert.ThrowsAnyAsync<XunitException>(() => ContractHandler.VerifyAsync("GET", "/api/ledger", status, mediaType, body));
}
