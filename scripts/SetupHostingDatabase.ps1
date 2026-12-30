<#
Chuẩn bị Database trên hosting: tạo bảng, nạp danh mục mẫu (nếu chọn) và tạo quản lý đầu tiên.
Chạy BuildHostingPackage.ps1 trước. Chuỗi kết nối nhập ẩn, chỉ giữ trong lúc chạy và không ghi ra file.
#>
[CmdletBinding()]
param([switch]$IncludeSampleData, [switch]$SkipManager)

$ErrorActionPreference = 'Stop'
$repoRoot = Split-Path -Parent $PSScriptRoot
$files = @('01_tao_bang.sql')
if ($IncludeSampleData) { $files += '02_du_lieu_mau.sql' }
$paths = @($files | ForEach-Object { Join-Path $repoRoot "deploy-output/$_" })
foreach ($path in $paths) { if (-not (Test-Path -LiteralPath $path)) { throw 'Chưa có gói. Hãy chạy scripts/BuildHostingPackage.ps1 trước.' } }

$previous = $env:ConnectionStrings__DefaultConnection
$previousPath = $env:PATH
$previousRoot = $env:DOTNET_ROOT
$connection = $null
try {
    $value = $previous
    if (-not $value) {
        $secure = Read-Host 'Dán chuỗi kết nối của Database trên hosting (nội dung được ẩn)' -AsSecureString
        $value = (New-Object Net.NetworkCredential('', $secure)).Password
    }
    if ($value -match '\{your_password\}') { throw 'Chuỗi kết nối vẫn còn {your_password}. Hãy thay bằng mật khẩu Database.' }

    $connection = New-Object Data.SqlClient.SqlConnection $value
    Write-Host "Server: $($connection.DataSource)"
    Write-Host "Database: $($connection.Database)"
    if ((Read-Host 'Gõ YES nếu đúng Database cần chuẩn bị') -cne 'YES') { Write-Host 'Đã hủy.'; return }

    # Database miễn phí tự ngủ: lần kết nối đầu đánh thức nó và có thể báo lỗi.
    for ($attempt = 1; ; $attempt++) {
        try { $connection.Open(); break }
        catch {
            $sqlError = $_.Exception.InnerException -as [Data.SqlClient.SqlException]
            if ($null -eq $sqlError -or $sqlError.Number -notin 40613, -2 -or $attempt -ge 6) { throw }
            Write-Host 'Database đang khởi động, thử lại sau 15 giây...'
            Start-Sleep -Seconds 15
        }
    }
    foreach ($path in $paths) {
        Write-Host "Đang chạy $(Split-Path -Leaf $path)"
        foreach ($batch in [regex]::Split([IO.File]::ReadAllText($path), '(?mi)^[ \t]*GO[ \t]*\r?$')) {
            if (-not $batch.Trim()) { continue }
            $command = $connection.CreateCommand()
            $command.CommandText = $batch
            $command.CommandTimeout = 180
            [void]$command.ExecuteNonQuery()
        }
    }
    $connection.Close()
    Write-Host 'Đã chuẩn bị xong bảng dữ liệu.'

    if (-not $SkipManager) {
        $userSdk = Join-Path $env:USERPROFILE '.dotnet'
        if (Test-Path -LiteralPath (Join-Path $userSdk 'sdk')) { $env:DOTNET_ROOT = $userSdk; $env:PATH = "$userSdk;$env:PATH" }
        $env:ConnectionStrings__DefaultConnection = $value
        & (Join-Path $PSScriptRoot 'CreateInitialManager.ps1')
    }
}
finally {
    if ($null -ne $connection) { $connection.Dispose() }
    $env:ConnectionStrings__DefaultConnection = $previous
    $env:PATH = $previousPath
    $env:DOTNET_ROOT = $previousRoot
}
