using Ledger.Api.Data;
using Microsoft.EntityFrameworkCore;

namespace Ledger.Api;

/// <summary>Outcome of an operation: a transaction on success, or an error code from the contract.</summary>
public sealed record OperationResult(SuspenseTransaction? Transaction, string? Error = null, bool Created = false, bool Replayed = false)
{
    public static OperationResult Rejected(string error) => new(null, error);
}

/// <summary>The only place where money moves.</summary>
public sealed class LedgerService(LedgerDb db, TimeProvider clock)
{
    public Task<LedgerAccount> GetLedgerAsync(CancellationToken ct) =>
        db.Ledger.AsNoTracking().SingleAsync(ct);

    public Task<List<SuspenseTransaction>> ListAsync(CancellationToken ct) =>
        db.Suspenses.AsNoTracking().OrderByDescending(x => x.Id).ToListAsync(ct);

    public Task<OperationResult> CreateAsync(string reference, long amountMinor) =>
        WithLockedLedgerAsync(async ledger =>
        {
            var existing = await FindAsync(reference);
            if (existing is not null)
                return existing.AmountMinor == amountMinor
                    ? new OperationResult(existing, Replayed: true)
                    : OperationResult.Rejected(ErrorCodes.ReferenceConflict);

            if (amountMinor > ledger.AvailableMinor)
                return OperationResult.Rejected(ErrorCodes.InsufficientFunds);

            var created = new SuspenseTransaction { Reference = reference, AmountMinor = amountMinor, CreatedAt = Now() };
            db.Suspenses.Add(created);
            ledger.ReservedMinor += amountMinor;
            return new OperationResult(created, Created: true);
        });

    public Task<OperationResult> CommitAsync(string reference) => CompleteAsync(reference, TransactionStatus.Committed);

    public Task<OperationResult> UnwindAsync(string reference) => CompleteAsync(reference, TransactionStatus.Unwound);

    private Task<OperationResult> CompleteAsync(string reference, TransactionStatus target) =>
        WithLockedLedgerAsync(async ledger =>
        {
            var transaction = await FindAsync(reference);
            if (transaction is null)
                return OperationResult.Rejected(ErrorCodes.UnknownReference);

            if (transaction.Status == target)
                return new OperationResult(transaction, Replayed: true);

            if (transaction.Status != TransactionStatus.Suspense)
                return OperationResult.Rejected(transaction.Status == TransactionStatus.Committed
                    ? ErrorCodes.AlreadyCommitted
                    : ErrorCodes.AlreadyUnwound);

            transaction.Status = target;
            transaction.CompletedAt = Now();
            ledger.ReservedMinor -= transaction.AmountMinor;
            if (target == TransactionStatus.Committed)
                ledger.BookedMinor -= transaction.AmountMinor;
            return new OperationResult(transaction);
        });

    /// <summary>
    /// Locks the ledger row before anything else is read, so the decision always sees the latest committed state.
    /// Takes no cancellation token: a client that disconnects must not interrupt a write.
    /// </summary>
    private async Task<OperationResult> WithLockedLedgerAsync(Func<LedgerAccount, Task<OperationResult>> decide)
    {
        await using var transaction = await db.Database.BeginTransactionAsync();
        var ledger = (await db.Ledger.FromSql($"SELECT * FROM ledger WHERE id = {LedgerAccount.SingleId} FOR UPDATE").ToListAsync()).Single();

        var result = await decide(ledger);

        if (db.ChangeTracker.HasChanges())
        {
            await db.SaveChangesAsync();
            await transaction.CommitAsync();
        }
        return result;
    }

    private Task<SuspenseTransaction?> FindAsync(string reference) =>
        db.Suspenses.SingleOrDefaultAsync(x => x.Reference == reference);

    /// <summary>PostgreSQL keeps microseconds; without truncating, a replay would return a different time.</summary>
    private DateTime Now()
    {
        var now = clock.GetUtcNow().UtcDateTime;
        return now.AddTicks(-(now.Ticks % TimeSpan.TicksPerMicrosecond));
    }
}
