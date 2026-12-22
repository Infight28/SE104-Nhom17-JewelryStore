using Microsoft.Data.SqlClient;

namespace JewelryStore.Tests.TestSupport;

public static class TestDatabaseGuard
{
    public static string CreateConnection(string serverConnection, string uniqueSuffix)
    {
        var builder = new SqlConnectionStringBuilder(serverConnection);
        // Chuỗi đầu vào chỉ trỏ master; tuyệt đối không dùng tên DB của người dùng làm đích xóa.
        if (!string.Equals(builder.InitialCatalog, "master", StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException("TEST_SQLSERVER_CONNECTION phải trỏ Database=master trên SQL Server test.");
        if (uniqueSuffix.Length != 32 || !uniqueSuffix.All(Uri.IsHexDigit))
            throw new ArgumentException("Mã database test không hợp lệ.", nameof(uniqueSuffix));
        builder.InitialCatalog = "JewelryStore_Test_" + uniqueSuffix;
        builder.ConnectTimeout = 30;
        return builder.ConnectionString;
    }

    public static void RequireOwnedDatabase(string connectionString, string ownedDatabase)
    {
        var actual = new SqlConnectionStringBuilder(connectionString).InitialCatalog;
        if (!string.Equals(actual, ownedDatabase, StringComparison.Ordinal) ||
            !actual.StartsWith("JewelryStore_Test_", StringComparison.Ordinal) ||
            actual.Length != "JewelryStore_Test_".Length + 32 ||
            !actual["JewelryStore_Test_".Length..].All(Uri.IsHexDigit))
            throw new InvalidOperationException("Không được xóa database ngoài database tạm của ca test.");
    }
}
