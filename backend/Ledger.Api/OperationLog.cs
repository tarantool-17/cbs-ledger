using Ledger.Api.Data;

namespace Ledger.Api;

/// <summary>Writes one line per financial operation. The JSON formatter escapes values, so input cannot forge a line.</summary>
public sealed class OperationLog(ILogger<OperationLog> log)
{
    public void Succeeded(string operation, SuspenseTransaction t, bool replayed, int httpStatus) =>
        Write(LogLevel.Information, operation, replayed ? "replayed" : "accepted", t.Reference, t.AmountMinor, httpStatus, t.Status, null, null);

    // Rejections are normal business results, not problems with the service.
    public void Rejected(string operation, string? reference, long? amountMinor, string code) =>
        Write(LogLevel.Information, operation, "rejected", reference, amountMinor, ErrorCodes.Describe(code).Status, null, code, null);

    public void Failed(string operation, string? reference, long? amountMinor, string code, Exception exception) =>
        Write(LogLevel.Error, operation, "failed", reference, amountMinor, ErrorCodes.Describe(code).Status, null, code, exception);

    private void Write(LogLevel level, string operation, string outcome, string? reference, long? amountMinor,
        int httpStatus, TransactionStatus? status, string? code, Exception? exception)
    {
        if (reference?.Length > SuspenseTransaction.MaxReferenceLength)
            reference = reference[..SuspenseTransaction.MaxReferenceLength];

        log.Log(level, exception,
            "Operation {Operation} {Outcome}: reference {Reference}, amount {AmountMinor}, HTTP {HttpStatus}, transaction status {TransactionStatus}, code {Code}",
            operation, outcome, reference, amountMinor, httpStatus, status, code);
    }
}
