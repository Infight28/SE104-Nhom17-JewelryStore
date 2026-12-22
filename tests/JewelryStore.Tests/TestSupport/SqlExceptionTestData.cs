using System.Reflection;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace JewelryStore.Tests.TestSupport;

internal static class SqlExceptionTestData
{
    // Synthetic exceptions exercise error handling; they do not cause a SQL Server deadlock.
    internal static SqlException Create(int number)
    {
        var errorConstructor = typeof(SqlError).GetConstructor(BindingFlags.Instance | BindingFlags.NonPublic,
            binder: null,
            [typeof(int), typeof(byte), typeof(byte), typeof(string), typeof(string), typeof(string),
                typeof(int), typeof(Exception)], modifiers: null)
            ?? throw new InvalidOperationException("The SqlClient test exception constructor changed.");
        var error = (SqlError)errorConstructor.Invoke(
            [number, (byte)1, (byte)13, "test-server", "Injected SQL error for a regression test.", "", 1, null]);
        var errors = (SqlErrorCollection)Activator.CreateInstance(typeof(SqlErrorCollection), nonPublic: true)!;
        typeof(SqlErrorCollection).GetMethod("Add", BindingFlags.Instance | BindingFlags.NonPublic)!
            .Invoke(errors, [error]);
        var factory = typeof(SqlException).GetMethod("CreateException", BindingFlags.Static | BindingFlags.NonPublic,
            binder: null, [typeof(SqlErrorCollection), typeof(string)], modifiers: null)
            ?? throw new InvalidOperationException("The SqlClient test exception factory changed.");
        return (SqlException)factory.Invoke(null, [errors, "16.0.0"])!;
    }

    internal static InvalidOperationException Wrapped(int number) =>
        new("A transient database failure was reported.", new DbUpdateException("The write failed.", Create(number)));
}
