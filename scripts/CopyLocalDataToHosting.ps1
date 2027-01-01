<#
Chép dữ liệu từ Database trên máy lên Database trên hosting (đã tạo bảng bằng SetupHostingDatabase.ps1).
- THAY THẾ toàn bộ danh mục, phiếu, báo cáo và quy định trên hosting; Database trên máy chỉ được đọc.
- Tài khoản và quyền riêng của từng tài khoản trên hosting giữ nguyên; nhân viên được thêm có quyền mặc định của vai trò. Nhân viên chỉ có trên máy được thêm nhưng không mang theo mật khẩu, nên chưa
  đăng nhập được cho tới khi quản lý đặt mật khẩu mới trên web.
- Phiếu do quản lý trên máy xử lý được ghi cho quản lý đang hoạt động trên hosting.
- Thêm -RemoveDemoAccounts để xóa các tài khoản có mã kết thúc bằng _DEMO trên hosting.
- Tất cả nằm trong một giao dịch: có lỗi thì hosting giữ nguyên như cũ.
#>
[CmdletBinding()]
param([string]$SourceConnection = 'Server=localhost;Database=JewelryStore_Dev;Trusted_Connection=True;TrustServerCertificate=True',
    [switch]$RemoveDemoAccounts)

$ErrorActionPreference = 'Stop'

function Read-Table($Connection, $Transaction, [string]$Sql) {
    $command = $Connection.CreateCommand()
    $command.CommandText = $Sql
    $command.Transaction = $Transaction
    $command.CommandTimeout = 120
    $table = New-Object Data.DataTable
    $reader = $command.ExecuteReader()
    try { $table.Load($reader) } finally { $reader.Dispose() }
    return , $table
}
function Invoke-Sql($Connection, $Transaction, [string]$Sql, [hashtable]$Values = @{}) {
    $command = $Connection.CreateCommand()
    $command.CommandText = $Sql
    $command.Transaction = $Transaction
    $command.CommandTimeout = 120
    foreach ($key in $Values.Keys) { [void]$command.Parameters.AddWithValue("@$key", $Values[$key]) }
    [void]$command.ExecuteNonQuery()
}
function Open-WithRetry($Connection) {
    # Database miễn phí tự ngủ: lần kết nối đầu đánh thức nó và có thể báo lỗi.
    for ($attempt = 1; ; $attempt++) {
        try { $Connection.Open(); return }
        catch {
            $sqlError = $_.Exception.InnerException -as [Data.SqlClient.SqlException]
            if ($null -eq $sqlError -or $sqlError.Number -notin 40613, -2 -or $attempt -ge 6) { throw }
            Write-Host 'Database đang khởi động, thử lại sau 15 giây...'
            Start-Sleep -Seconds 15
        }
    }
}

$target = $null
$source = New-Object Data.SqlClient.SqlConnection $SourceConnection
try {
    $value = $env:ConnectionStrings__DefaultConnection
    if (-not $value) {
        $secure = Read-Host 'Dán chuỗi kết nối của Database trên hosting (nội dung được ẩn)' -AsSecureString
        $value = (New-Object Net.NetworkCredential('', $secure)).Password
    }
    if ($value -match '\{your_password\}') { throw 'Chuỗi kết nối vẫn còn {your_password}. Hãy thay bằng mật khẩu Database.' }
    $target = New-Object Data.SqlClient.SqlConnection $value

    $source.Open()
    Open-WithRetry $target
    $identity = 'SELECT CONCAT(CONVERT(nvarchar(200), @@SERVERNAME), N''|'', DB_NAME()) AS Id'
    if ((Read-Table $source $null $identity).Rows[0].Id -eq (Read-Table $target $null $identity).Rows[0].Id) {
        throw 'Nguồn và đích là cùng một Database. Đã dừng.'
    }
    $migrations = 'SELECT MigrationId FROM [__EFMigrationsHistory] ORDER BY MigrationId'
    $sourceVersion = (Read-Table $source $null $migrations).Rows | ForEach-Object { $_.MigrationId }
    $targetVersion = (Read-Table $target $null $migrations).Rows | ForEach-Object { $_.MigrationId }
    if (($sourceVersion -join ',') -ne ($targetVersion -join ',')) {
        throw 'Cấu trúc hai Database khác phiên bản. Hãy cập nhật migration cho cả hai rồi chạy lại.'
    }

    # Bảng cha đứng trước bảng con.
    $names = @((Read-Table $source $null "SELECT name FROM sys.tables WHERE name NOT IN ('__EFMigrationsHistory') ORDER BY name").Rows | ForEach-Object { $_.name })
    $links = @((Read-Table $source $null 'SELECT OBJECT_NAME(parent_object_id) AS Child, OBJECT_NAME(referenced_object_id) AS Parent FROM sys.foreign_keys WHERE parent_object_id <> referenced_object_id').Rows)
    $ordered = New-Object Collections.Generic.List[string]
    while ($ordered.Count -lt $names.Count) {
        $ready = @($names | Where-Object { $name = $_; -not $ordered.Contains($name) -and -not ($links | Where-Object { $_.Child -eq $name -and -not $ordered.Contains($_.Parent) }) })
        if ($ready.Count -eq 0) { throw 'Không xác định được thứ tự bảng.' }
        $ready | ForEach-Object { $ordered.Add($_) }
    }
    $dataTables = @($ordered | Where-Object { $_ -notin 'NGUOIDUNG', 'QUYENNGUOIDUNG' })

    Write-Host "Nguồn (chỉ đọc): $($source.DataSource) / $($source.Database)"
    Write-Host "Đích (bị thay thế): $($target.DataSource) / $($target.Database)"
    $dataTables | ForEach-Object {
        $count = "SELECT COUNT(*) AS N FROM [$_]"
        [pscustomobject]@{ Bang = $_; TrenMay = (Read-Table $source $null $count).Rows[0].N; TrenHosting = (Read-Table $target $null $count).Rows[0].N }
    } | Format-Table -AutoSize | Out-String | Write-Host
    if ($RemoveDemoAccounts) {
        $demo = @((Read-Table $target $null "SELECT MaNV, TenDangNhap FROM NGUOIDUNG WHERE MaNV LIKE '%[_]DEMO' ORDER BY MaNV").Rows)
        Write-Host "Tài khoản sẽ bị xóa trên hosting: $(if ($demo.Count) { ($demo | ForEach-Object { "$($_.MaNV) ($($_.TenDangNhap))" }) -join ', ' } else { 'không có' })"
    }
    Write-Host 'Dữ liệu cột TrenHosting sẽ bị xóa và thay bằng dữ liệu trên máy.'
    if ((Read-Host 'Gõ THAY THE để tiếp tục') -cne 'THAY THE') { Write-Host 'Đã hủy, chưa thay đổi gì.'; return }

    $read = $source.BeginTransaction([Data.IsolationLevel]::Serializable)
    $write = $target.BeginTransaction([Data.IsolationLevel]::Serializable)
    try {
        for ($i = $dataTables.Count - 1; $i -ge 0; $i--) { Invoke-Sql $target $write "DELETE FROM [$($dataTables[$i])]" }

        if ($RemoveDemoAccounts) { Invoke-Sql $target $write "DELETE FROM NGUOIDUNG WHERE MaNV LIKE '%[_]DEMO'" }
        $existing = @((Read-Table $target $write 'SELECT MaNV, TenDangNhap, VaiTro, TinhTrang FROM NGUOIDUNG').Rows)
        $managers = @($existing | Where-Object { $_.VaiTro -eq 'QuanLy' -and $_.TinhTrang -eq 'Đang làm việc' })
        if ($managers.Count -eq 0) { throw 'Hosting không còn quản lý đang hoạt động. Hãy tạo bằng SetupHostingDatabase.ps1 trước.' }
        $logins = New-Object Collections.Generic.List[string]
        $existing | ForEach-Object { $logins.Add($_.TenDangNhap.ToLowerInvariant()) }
        $replaceId = @{}
        foreach ($user in (Read-Table $source $read 'SELECT MaNV, TenNV, TenDangNhap, VaiTro, TinhTrang, CoQuyenChuyenNguoc FROM NGUOIDUNG').Rows) {
            if ($user.VaiTro -eq 'QuanLy') {
                if (@($managers | Where-Object { $_.MaNV -eq $user.MaNV }).Count -eq 0) { $replaceId[$user.MaNV] = $managers[0].MaNV }
                continue
            }
            $same = $existing | Where-Object { $_.MaNV -eq $user.MaNV }
            if ($same) {
                if ($same.VaiTro -ne $user.VaiTro) { throw "Mã nhân viên $($user.MaNV) có vai trò khác nhau giữa hai Database." }
                continue
            }
            $login = $user.TenDangNhap
            if ($logins.Contains($login.ToLowerInvariant())) { $login = 'cu_' + [guid]::NewGuid().ToString('N').Substring(0, 12) }
            $logins.Add($login.ToLowerInvariant())
            Invoke-Sql $target $write 'INSERT INTO NGUOIDUNG (MaNV, TenNV, TenDangNhap, MatKhau, VaiTro, TinhTrang, CoQuyenChuyenNguoc) VALUES (@id, @name, @login, @lock, @role, @status, @revert)' @{
                id = $user.MaNV; name = $user.TenNV; login = $login; role = $user.VaiTro; status = $user.TinhTrang; revert = $user.CoQuyenChuyenNguoc
                lock = 'KHOA:' + [guid]::NewGuid().ToString('N') # không phải mã băm hợp lệ nên không đăng nhập được
            }
        }
        $staffColumns = @((Read-Table $source $read "SELECT OBJECT_NAME(parent_object_id) AS T, COL_NAME(parent_object_id, parent_column_id) AS C FROM sys.foreign_key_columns WHERE referenced_object_id = OBJECT_ID(N'NGUOIDUNG')").Rows)

        foreach ($name in $dataTables) {
            $columns = @((Read-Table $source $read "SELECT name FROM sys.columns WHERE object_id = OBJECT_ID(N'[$name]') AND is_computed = 0 ORDER BY column_id").Rows | ForEach-Object { $_.name })
            $rows = Read-Table $source $read ('SELECT ' + (($columns | ForEach-Object { "[$_]" }) -join ', ') + " FROM [$name]")
            foreach ($link in @($staffColumns | Where-Object { $_.T -eq $name })) {
                $rows.Columns[$link.C].ReadOnly = $false
                foreach ($row in $rows.Rows) { if ($row[$link.C] -isnot [DBNull] -and $replaceId.ContainsKey($row[$link.C])) { $row[$link.C] = $replaceId[$row[$link.C]] } }
            }
            if ($rows.Rows.Count -gt 0) {
                $options = [Data.SqlClient.SqlBulkCopyOptions]'KeepIdentity, KeepNulls, CheckConstraints'
                $bulk = New-Object Data.SqlClient.SqlBulkCopy($target, $options, $write)
                try {
                    $bulk.DestinationTableName = "[$name]"
                    $bulk.BulkCopyTimeout = 120
                    foreach ($column in $columns) { [void]$bulk.ColumnMappings.Add($column, $column) }
                    $bulk.WriteToServer($rows)
                }
                finally { $bulk.Close() }
            }
            $copied = (Read-Table $target $write "SELECT COUNT(*) AS N FROM [$name]").Rows[0].N
            if ($copied -ne $rows.Rows.Count) { throw "Bảng $name chép không đủ dòng." }
        }
        $write.Commit()
    }
    catch {
        try { $write.Rollback() } catch { }
        Write-Host 'Có lỗi, hosting được giữ nguyên như trước khi chạy.'
        throw
    }
    finally { $read.Dispose() }
    Write-Host 'Đã chép xong dữ liệu lên hosting.'
}
finally {
    $source.Dispose()
    if ($null -ne $target) { $target.Dispose() }
}
