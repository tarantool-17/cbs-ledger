using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Logging;
using Npgsql;

namespace Ledger.Api.Tests;

/// <summary>Gives each test the real API on a random port, with its own database.</summary>
public abstract class LedgerTest : IAsyncLifetime
{
    private static readonly string Server = Environment.GetEnvironmentVariable("LEDGER_TEST_DB")
        ?? throw new InvalidOperationException("Set LEDGER_TEST_DB to a PostgreSQL connection string, or run backend/test.sh.");

    private readonly string _database = $"ledger_{Guid.NewGuid():N}";
    protected string ConnectionString =>
        new NpgsqlConnectionStringBuilder(Server) { Database = _database, MaxPoolSize = 20 }.ConnectionString;

    /// <summary>What the API connects to. Tests can put something in between.</summary>
    protected virtual string ApiConnectionString => ConnectionString;

    protected LogLines Logs { get; } = new();

    private WebApplicationFactory<Program> _app = null!;
    protected HttpClient Api { get; private set; } = null!;

    public async Task InitializeAsync()
    {
        await ExecuteAsync(Server, $"CREATE DATABASE {_database}");
        StartApi();
    }

    public async Task DisposeAsync()
    {
        await StopApiAsync();
        await ExecuteAsync(Server, $"DROP DATABASE {_database} WITH (FORCE)");
    }

    protected async Task RestartApiAsync()
    {
        await StopApiAsync();
        StartApi();
    }

    private void StartApi()
    {
        _app = new WebApplicationFactory<Program>().WithWebHostBuilder(host => host
            .UseSetting("ConnectionStrings:Ledger", ApiConnectionString)
            .UseSetting("urls", "http://127.0.0.1:0")
            .ConfigureLogging(logging => logging.ClearProviders().AddProvider(Logs)));
        _app.UseKestrel();
        _app.StartServer();
        Api = new HttpClient(new ContractHandler(new SocketsHttpHandler())) { BaseAddress = _app.ClientOptions.BaseAddress };
    }

    private async Task StopApiAsync()
    {
        Api.Dispose();
        await _app.DisposeAsync();
    }

    protected Task SqlAsync(string sql) => ExecuteAsync(ConnectionString, sql);

    private static async Task ExecuteAsync(string connectionString, string sql)
    {
        await using var db = NpgsqlDataSource.Create(connectionString);
        await using var command = db.CreateCommand(sql);
        await command.ExecuteNonQueryAsync();
    }

    protected Task<HttpResponseMessage> CreateAsync(string reference, long amountMinor) =>
        Api.PostAsJsonAsync("/api/suspenses", new { reference, amountMinor });

    protected Task<HttpResponseMessage> CreateRawAsync(string body, string contentType = "application/json")
    {
        var content = new StringContent(body, Encoding.UTF8);
        content.Headers.ContentType = MediaTypeHeaderValue.Parse(contentType);
        return Api.PostAsync("/api/suspenses", content);
    }

    protected Task<HttpResponseMessage> CommitAsync(string reference) => Api.PostAsync($"/api/suspenses/{reference}/commit", null);

    protected Task<HttpResponseMessage> UnwindAsync(string reference) => Api.PostAsync($"/api/suspenses/{reference}/unwind", null);

    protected async Task<LedgerResponse> LedgerAsync() => (await Api.GetFromJsonAsync<LedgerResponse>("/api/ledger"))!;

    protected async Task<TransactionResponse[]> ListAsync() => (await Api.GetFromJsonAsync<TransactionResponse[]>("/api/suspenses"))!;

    protected async Task AssertBalancesAsync(long booked, long reserved, long available) =>
        Assert.Equal(new LedgerResponse("EUR", booked, reserved, available), await LedgerAsync());

    /// <summary>The stored balances must always equal what the transactions add up to.</summary>
    protected async Task AssertBalancesMatchTransactionsAsync()
    {
        var transactions = await ListAsync();
        var committed = transactions.Where(t => t.Status == "Committed").Sum(t => t.AmountMinor);
        var reserved = transactions.Where(t => t.Status == "Suspense").Sum(t => t.AmountMinor);
        await AssertBalancesAsync(100_000 - committed, reserved, 100_000 - committed - reserved);
    }

    protected static async Task<TransactionResponse> SucceedsAsync(Task<HttpResponseMessage> call, HttpStatusCode status = HttpStatusCode.OK)
    {
        using var response = await call;
        Assert.Equal(status, response.StatusCode);
        return (await response.Content.ReadFromJsonAsync<TransactionResponse>())!;
    }

    protected static async Task RejectedAsync(Task<HttpResponseMessage> call, int status, string code)
    {
        using var response = await call;
        Assert.Equal((status, code), ((int)response.StatusCode, await CodeAsync(response)));
    }

    protected static async Task<string> CodeAsync(HttpResponseMessage response) =>
        (await response.Content.ReadFromJsonAsync<Problem>())!.Code;

    private sealed record Problem(string Code);
}
