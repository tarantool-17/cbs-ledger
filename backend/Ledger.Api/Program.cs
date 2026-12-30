using Ledger.Api;
using Ledger.Api.Data;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.EntityFrameworkCore;
using Npgsql;

var builder = WebApplication.CreateBuilder(args);

var connectionString = builder.Configuration.GetConnectionString("Ledger")
    ?? throw new InvalidOperationException("Connection string 'Ledger' is not configured.");
builder.Services.AddSingleton(_ => NpgsqlDataSource.Create(connectionString));
builder.Services.AddDbContext<LedgerDb>((services, options) => options.UseNpgsql(services.GetRequiredService<NpgsqlDataSource>()));
builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddScoped<LedgerService>();
builder.Services.AddSingleton<OperationLog>();

var app = builder.Build();

// Runs before the API accepts requests. The first migration also creates the initial balance.
await using (var scope = app.Services.CreateAsyncScope())
{
    await scope.ServiceProvider.GetRequiredService<LedgerDb>().Database.MigrateAsync();
}

app.UseExceptionHandler(handler => handler.Run(context =>
{
    var exception = context.Features.Get<IExceptionHandlerFeature>()!.Error;
    return ErrorCodes.ToProblem(DatabaseOutage.ToErrorCode(exception)).ExecuteAsync(context);
}));

app.MapLedger();

app.MapGet("/health", async (NpgsqlDataSource db, ILogger<Program> log, CancellationToken ct) =>
{
    try
    {
        await using var command = db.CreateCommand("SELECT 1");
        await command.ExecuteScalarAsync(ct);
        return Results.Ok(new { status = "healthy" });
    }
    catch (Exception e) when (DatabaseOutage.ToErrorCode(e) == ErrorCodes.LedgerUnavailable)
    {
        log.LogWarning("Health check failed: {Reason}", e.Message);
        return Results.Json(new { status = "unhealthy" }, statusCode: StatusCodes.Status503ServiceUnavailable);
    }
});

app.Run();
