using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace JewelryStore.Web.Services.Common;

internal static class DatabaseWriteConflicts
{
    internal static bool IsDeadlock(Exception exception) =>
        ExceptionChain(exception).Any(cause => cause is SqlException { Number: 1205 });

    internal static bool IsWriteConflict(Exception exception) =>
        ExceptionChain(exception).Any(cause => cause is DbUpdateConcurrencyException ||
            cause is SqlException { Number: 1205 or 1222 or 2601 or 2627 });

    // EF may wrap SqlException inside both DbUpdateException and InvalidOperationException.
    private static IEnumerable<Exception> ExceptionChain(Exception exception)
    {
        for (Exception? current = exception; current is not null; current = current.InnerException)
            yield return current;
    }
}
