namespace Ledger.Api.Data;

public enum TransactionStatus
{
    Suspense,
    Committed,
    Unwound,
}

public sealed class SuspenseTransaction
{
    public const int MaxReferenceLength = 100;

    public long Id { get; init; }
    public required string Reference { get; init; }
    public required long AmountMinor { get; init; }
    public TransactionStatus Status { get; set; }
    public required DateTime CreatedAt { get; init; }
    public DateTime? CompletedAt { get; set; }
}
