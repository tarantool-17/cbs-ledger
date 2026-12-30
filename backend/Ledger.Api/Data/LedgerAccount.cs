namespace Ledger.Api.Data;

/// <summary>The single ledger row. Every write locks it first, so operations run one at a time.</summary>
public sealed class LedgerAccount
{
    public const int SingleId = 1;
    public const long InitialBookedMinor = 100_000;

    public int Id { get; init; }
    public long BookedMinor { get; set; }
    public long ReservedMinor { get; set; }
    public long AvailableMinor => BookedMinor - ReservedMinor;
}
