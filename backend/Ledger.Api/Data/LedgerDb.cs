using Microsoft.EntityFrameworkCore;

namespace Ledger.Api.Data;

public sealed class LedgerDb(DbContextOptions<LedgerDb> options) : DbContext(options)
{
    public DbSet<LedgerAccount> Ledger => Set<LedgerAccount>();
    public DbSet<SuspenseTransaction> Suspenses => Set<SuspenseTransaction>();

    // The check constraints repeat the service's rules on purpose: they hold even if the code has a bug.
    protected override void OnModelCreating(ModelBuilder model)
    {
        model.Entity<LedgerAccount>(e =>
        {
            e.ToTable("ledger", t =>
            {
                t.HasCheckConstraint("ck_ledger_single_row", $"id = {LedgerAccount.SingleId}");
                t.HasCheckConstraint("ck_ledger_booked", "booked_minor >= 0");
                t.HasCheckConstraint("ck_ledger_reserved", "reserved_minor >= 0 AND reserved_minor <= booked_minor");
            });
            e.Property(x => x.Id).HasColumnName("id").ValueGeneratedNever();
            e.Property(x => x.BookedMinor).HasColumnName("booked_minor");
            e.Property(x => x.ReservedMinor).HasColumnName("reserved_minor");
            e.HasData(new LedgerAccount { Id = LedgerAccount.SingleId, BookedMinor = LedgerAccount.InitialBookedMinor });
        });

        model.Entity<SuspenseTransaction>(e =>
        {
            e.ToTable("suspenses", t =>
            {
                t.HasCheckConstraint("ck_suspenses_reference", "reference <> ''");
                t.HasCheckConstraint("ck_suspenses_amount", "amount_minor > 0");
                t.HasCheckConstraint("ck_suspenses_status", "status IN ('Suspense', 'Committed', 'Unwound')");
                t.HasCheckConstraint("ck_suspenses_completed", "(status = 'Suspense') = (completed_at IS NULL)");
            });
            e.Property(x => x.Id).HasColumnName("id");
            e.Property(x => x.Reference).HasColumnName("reference").HasMaxLength(SuspenseTransaction.MaxReferenceLength);
            e.Property(x => x.AmountMinor).HasColumnName("amount_minor");
            e.Property(x => x.Status).HasColumnName("status").HasMaxLength(20).HasConversion<string>();
            e.Property(x => x.CreatedAt).HasColumnName("created_at");
            e.Property(x => x.CompletedAt).HasColumnName("completed_at");
            e.HasIndex(x => x.Reference).IsUnique();
        });
    }
}
