using Ledger.Api.Data;
using Microsoft.AspNetCore.Mvc;

namespace Ledger.Api;

public sealed record LedgerResponse(string Currency, long BookedMinor, long ReservedMinor, long AvailableMinor);

public sealed record TransactionResponse(string Reference, long AmountMinor, string Status, DateTime CreatedAt, DateTime? CompletedAt)
{
    public static TransactionResponse From(SuspenseTransaction t) =>
        new(t.Reference, t.AmountMinor, t.Status.ToString(), t.CreatedAt, t.CompletedAt);
}

public static class Endpoints
{
    public static void MapLedger(this WebApplication app)
    {
        app.MapGet("/api/ledger", async (LedgerService service, CancellationToken ct) =>
        {
            var ledger = await service.GetLedgerAsync(ct);
            return new LedgerResponse("EUR", ledger.BookedMinor, ledger.ReservedMinor, ledger.AvailableMinor);
        });

        app.MapGet("/api/suspenses", async (LedgerService service, CancellationToken ct) =>
            (await service.ListAsync(ct)).Select(TransactionResponse.From));

        app.MapPost("/api/suspenses", async (HttpRequest request, LedgerService service, OperationLog log) =>
        {
            var input = await CreateSuspenseRequest.ReadAsync(request);
            return await RunAsync(log, "create", input.Reference, input.AmountMinor, input.Error,
                () => service.CreateAsync(input.Reference!, input.AmountMinor!.Value));
        }).WithMetadata(new RequestSizeLimitAttribute(CreateSuspenseRequest.MaxBodyBytes));

        app.MapPost("/api/suspenses/{reference}/commit", (string reference, LedgerService service, OperationLog log) =>
            CompleteAsync(log, "commit", reference, service.CommitAsync));

        app.MapPost("/api/suspenses/{reference}/unwind", (string reference, LedgerService service, OperationLog log) =>
            CompleteAsync(log, "unwind", reference, service.UnwindAsync));
    }

    private static Task<IResult> CompleteAsync(OperationLog log, string operation, string reference, Func<string, Task<OperationResult>> complete)
    {
        var error = CreateSuspenseRequest.IsValidReference(reference) ? null : ErrorCodes.InvalidReference;
        return RunAsync(log, operation, reference, null, error, () => complete(reference));
    }

    /// <summary>Runs an operation and logs its outcome exactly once, whatever happens.</summary>
    private static async Task<IResult> RunAsync(OperationLog log, string operation, string? reference, long? amountMinor,
        string? inputError, Func<Task<OperationResult>> run)
    {
        OperationResult result;
        try
        {
            result = inputError is null ? await run() : OperationResult.Rejected(inputError);
        }
        catch (Exception e)
        {
            var code = DatabaseOutage.ToErrorCode(e);
            log.Failed(operation, reference, amountMinor, code, e);
            return ErrorCodes.ToProblem(code);
        }

        if (result.Transaction is not { } transaction)
        {
            log.Rejected(operation, reference, amountMinor, result.Error!);
            return ErrorCodes.ToProblem(result.Error!);
        }

        var status = result.Created ? StatusCodes.Status201Created : StatusCodes.Status200OK;
        log.Succeeded(operation, transaction, result.Replayed, status);
        return Results.Json(TransactionResponse.From(transaction), statusCode: status);
    }
}
