using System.Net.Sockets;
using Npgsql;

namespace Ledger.Api;

public static class DatabaseOutage
{
    /// <summary>
    /// The contract code for an unexpected exception. EF Core wraps the original, so inner exceptions count too.
    /// Only real outages become 503; anything else stays an internal error, so bugs are not hidden.
    /// </summary>
    public static string ToErrorCode(Exception exception)
    {
        for (var e = exception; e is not null; e = e.InnerException)
        {
            if (IsOutage(e))
                return ErrorCodes.LedgerUnavailable;
        }
        return ErrorCodes.InternalError;
    }

    private static bool IsOutage(Exception e) => e switch
    {
        // The database answered. 08: connection lost, 53: out of resources, 57P: shutting down or starting.
        PostgresException p => p.SqlState.StartsWith("08") || p.SqlState.StartsWith("53") || p.SqlState.StartsWith("57P"),
        // The database did not answer: unreachable, connection cut or timed out.
        NpgsqlException or TimeoutException or SocketException => true,
        _ => false,
    };
}
