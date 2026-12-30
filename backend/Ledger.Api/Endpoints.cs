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

        app.MapPost("/api/suspenses", async (HttpRequest request, LedgerService service) =>
        {
            var (reference, amountMinor, error) = await CreateSuspenseRequest.ReadAsync(request);
            return error is null ? ToResult(await service.CreateAsync(reference, amountMinor)) : ErrorCodes.ToProblem(error);
        }).WithMetadata(new RequestSizeLimitAttribute(CreateSuspenseRequest.MaxBodyBytes));

        app.MapPost("/api/suspenses/{reference}/commit", (string reference, LedgerService service) =>
            CompleteAsync(reference, service.CommitAsync));

        app.MapPost("/api/suspenses/{reference}/unwind", (string reference, LedgerService service) =>
            CompleteAsync(reference, service.UnwindAsync));
    }

    private static async Task<IResult> CompleteAsync(string reference, Func<string, Task<OperationResult>> complete) =>
        CreateSuspenseRequest.IsValidReference(reference)
            ? ToResult(await complete(reference))
            : ErrorCodes.ToProblem(ErrorCodes.InvalidReference);

    private static IResult ToResult(OperationResult result) =>
        result.Transaction is null
            ? ErrorCodes.ToProblem(result.Error!)
            : Results.Json(TransactionResponse.From(result.Transaction), statusCode: result.Created ? 201 : 200);
}
